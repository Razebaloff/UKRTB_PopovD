using System.Diagnostics;
using System.Drawing.Imaging;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace LP_PopovD_App
{
    // Все кадры — нативные 32 bpp PArgb, без JPEG, уменьшения размера
    // или потери пикселей. XOR с чистой сценой делает неизменный фон нулями.
    internal static class LoginFramePixels
    {
        internal static void Read(Bitmap bitmap,byte[] buffer)
        {
            int row=checked(bitmap.Width*4);
            var data=bitmap.LockBits(new Rectangle(Point.Empty,bitmap.Size),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
            try
            {
                if(data.Stride==row)Marshal.Copy(data.Scan0,buffer,0,buffer.Length);
                else for(int y=0;y<bitmap.Height;y++)Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),buffer,y*row,row);
            }
            finally{bitmap.UnlockBits(data);}
        }
        internal static void Write(Bitmap bitmap,byte[] buffer)
        {
            int row=checked(bitmap.Width*4);
            var data=bitmap.LockBits(new Rectangle(Point.Empty,bitmap.Size),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
            try
            {
                if(data.Stride==row)Marshal.Copy(buffer,0,data.Scan0,buffer.Length);
                else for(int y=0;y<bitmap.Height;y++)Marshal.Copy(buffer,y*row,IntPtr.Add(data.Scan0,y*data.Stride),row);
            }
            finally{bitmap.UnlockBits(data);}
        }
        internal static void Xor(byte[] data,byte[] baseline)
        {
            var a=MemoryMarshal.Cast<byte,ulong>(data.AsSpan());
            var b=MemoryMarshal.Cast<byte,ulong>(baseline.AsSpan());
            for(int i=0;i<a.Length;i++)a[i]^=b[i];
            for(int i=a.Length*8;i<data.Length;i++)data[i]^=baseline[i];
        }
    }

    internal sealed class LoginSuccessFrames : IDisposable
    {
        private const int Fps=60;
        private const int FrameCount=LoginSuccessDrawing.DurationMilliseconds*Fps/1000+1;
        private const long CacheLimit=384L*1024*1024;
        private readonly object gate=new();
        private readonly Size size;
        private readonly byte[] baseline,decode;
        private readonly byte[][] cached;
        private Bitmap front,back;
        private bool started,running,disposed,released,failed,finishSoon;
        private int published,painted=-1,paintCount,skipped;
        private readonly List<double> decodeTimes=new(FrameCount),paintGaps=new(FrameCount);
        private readonly Stopwatch playback=new();
        private double lastPaint,prepareMs;
        private long cacheBytes;
        internal LoginSuccessFrames(LoginSuccessDrawing drawing,Size size,CancellationToken cancel=default)
        {
            this.size=size;
            var preparation=Stopwatch.StartNew();
            int bytes=checked(size.Width*size.Height*4);
            baseline=new byte[bytes];decode=new byte[bytes];cached=new byte[FrameCount][];
            drawing.CopyCleanPixels(baseline);
            front=new Bitmap(size.Width,size.Height,PixelFormat.Format32bppPArgb);
            try
            {
                back=new Bitmap(size.Width,size.Height,PixelFormat.Format32bppPArgb);
                try
                {
                    front.SetResolution(96,96);back.SetResolution(96,96);
                    byte[] compressed=new byte[BrotliEncoder.GetMaxCompressedLength(bytes)];
                    // Один рендерер и один полноразмерный временный кадр:
                    // нет конкурирующих GDI+ операций и роста памяти на число кадров.
                    {
                        // Нулевой кадр и далее строго 60 кадров/с.
                        for(int i=0;i<FrameCount;i++)
                        {
                            cancel.ThrowIfCancellationRequested();
                            using(Graphics target=Graphics.FromImage(back))drawing.Draw(target,i*1000f/Fps);
                            LoginFramePixels.Read(back,decode);
                            LoginFramePixels.Xor(decode,baseline);
                            if(!BrotliEncoder.TryCompress(decode,compressed,out int written,quality:1,window:22))
                                throw new InvalidOperationException("Не удалось сжать кадр анимации.");
                            cacheBytes+=written;
                            if(cacheBytes>CacheLimit)
                                throw new InvalidOperationException("Недостаточно бюджета памяти для полноразмерной анимации.");
                            cached[i]=compressed.AsSpan(0,written).ToArray();
                        }
                    }
                    Decode(0,front);
                    prepareMs=preparation.Elapsed.TotalMilliseconds;
                }
                catch{back.Dispose();throw;}
            }
            catch{front.Dispose();throw;}
        }

        private void Decode(int index,Bitmap target)
        {
            if(!BrotliDecoder.TryDecompress(cached[index],decode,out int written)||written!=decode.Length)
                throw new InvalidDataException("Повреждён кэш кадра.");
            LoginFramePixels.Xor(decode,baseline);
            LoginFramePixels.Write(target,decode);
        }

        internal bool Finished{get{lock(gate)return failed||(published==FrameCount-1&&painted==published);}}
        internal void Start(Action frameReady)
        {
            lock(gate)
            {
                if(started||disposed)return;
                started=running=true;
                _=Task.Run(()=>PlayAsync(frameReady));
            }
        }
        internal void Request(float milliseconds)
        {
            if(milliseconds<LoginSuccessDrawing.DurationMilliseconds)return;
            lock(gate){if(!disposed)finishSoon=true;}
        }

        [DllImport("winmm.dll",ExactSpelling=true)] private static extern uint timeBeginPeriod(uint period);
        [DllImport("winmm.dll",ExactSpelling=true)] private static extern uint timeEndPeriod(uint period);

        private async Task PlayAsync(Action frameReady)
        {
            bool precise=false;
            try
            {
                precise=OperatingSystem.IsWindows()&&timeBeginPeriod(1)==0;
                playback.Start();
                int index=1;
                while(index<FrameCount)
                {
                    lock(gate)
                    {
                        if(disposed)break;
                        if(finishSoon)index=FrameCount-1;
                    }
                    // Готовим следующий кадр заранее, пока отображается предыдущий.
                    long start=Stopwatch.GetTimestamp();
                    Decode(index,back);
                    double decodeMs=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                    double target=index*1000d/Fps;
                    if(index==FrameCount-1)
                    {
                        lock(gate){if(finishSoon)target=playback.Elapsed.TotalMilliseconds;}
                    }
                    double wait=target-playback.Elapsed.TotalMilliseconds;
                    if(wait>0)await Task.Delay(Math.Max(1,(int)Math.Ceiling(wait))).ConfigureAwait(false);
                    lock(gate)
                    {
                        if(disposed)break;
                        decodeTimes.Add(decodeMs);
                        (front,back)=(back,front);published=index;
                    }
                    frameReady();
                    index++;
                }
            }
            catch(Exception e)
            {
                Trace.WriteLine("Login playback: "+e.GetType().Name);
                lock(gate){if(!disposed)failed=true;}
            }
            finally
            {
                if(precise)timeEndPeriod(1);
                lock(gate)
                {
                    running=false;
                    if(disposed)Release();
                }
            }
        }

        internal void Draw(Graphics g)
        {
            lock(gate)
            {
                if(disposed)return;
                // Ровно одна копия готового кадра без масштабирования.
                g.DrawImageUnscaled(front,0,0);
                if(painted==published)return;
                if(painted>=0)
                {
                    skipped+=Math.Max(0,published-painted-1);
                    paintGaps.Add(playback.Elapsed.TotalMilliseconds-lastPaint);
                }
                lastPaint=playback.Elapsed.TotalMilliseconds;
                painted=published;paintCount++;
            }
        }
        internal Bitmap? Snapshot()
        {
            lock(gate)return disposed||failed?null:front.Clone(new Rectangle(Point.Empty,size),PixelFormat.Format32bppPArgb);
        }
        private void Release()
        {
            if(released)return;
            released=true;
            front.Dispose();back.Dispose();
            // Кадры с полями авторизации остаются только в памяти.
            // Отчёт не содержит логинов, кодов, паролей или изображений.
            Array.Clear(baseline);Array.Clear(decode);
            foreach(byte[] frame in cached)if(frame!=null)Array.Clear(frame);
            var report=new
            {
                version="prepared-frames-v1",width=size.Width,height=size.Height,
                targetFps=Fps,expectedFrames=FrameCount,paintedFrames=paintCount,skippedFrames=skipped,
                preparationMs=prepareMs,compressedMiB=cacheBytes/1048576d,
                playbackMs=lastPaint,decodeP95Ms=P95(decodeTimes),paintGapP95Ms=P95(paintGaps),
                maxPaintGapMs=paintGaps.Count==0?0:paintGaps.Max(),completed=painted==FrameCount-1&&!failed
            };
            _=Task.Run(()=>
            {
                try
                {
                    string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LP_PopovD_App","diagnostics");
                    Directory.CreateDirectory(dir);
                    File.WriteAllText(Path.Combine(dir,"login-playback.json"),JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true}));
                }
                catch(Exception e){Trace.WriteLine("Login diagnostics: "+e.GetType().Name);}
            });
        }
        private static double P95(List<double> values)
        {
            if(values.Count==0)return 0;
            values.Sort();return values[(int)Math.Ceiling(values.Count*.95)-1];
        }
        public void Dispose()
        {
            lock(gate)
            {
                if(disposed)return;
                disposed=true;
                if(!running)Release();
            }
        }
    }
}
