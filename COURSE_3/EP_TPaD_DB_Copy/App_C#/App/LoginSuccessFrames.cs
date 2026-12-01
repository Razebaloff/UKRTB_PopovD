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
            int stride=System.Numerics.Vector<byte>.Count,i=0;
            for(;i<=data.Length-stride;i+=stride)
                (new System.Numerics.Vector<byte>(data,i)^new System.Numerics.Vector<byte>(baseline,i)).CopyTo(data,i);
            for(;i<data.Length;i++)data[i]^=baseline[i];
        }
    }

    internal sealed class LoginSuccessFrames : IDisposable
    {
        private const int Fps=60;
        private const int FrameCount=LoginSuccessDrawing.DurationMilliseconds*Fps/1000+1;
        private const long CacheLimit=384L*1024*1024;
        private readonly object gate=new();
        private readonly Size size;
        private readonly byte[] baseline;
        private byte[] front,back;
        private readonly byte[][] cached;
        private bool started,running,disposed,released,failed,finishSoon;
        private int published,painted=-1,paintCount,skipped,nativeFallbacks;
        private readonly List<double> decodeTimes=new(FrameCount),paintGaps=new(FrameCount),presentTimes=new(FrameCount);
        private readonly Stopwatch playback=new();
        private double lastPaint,firstPaint,prepareMs;
        private long cacheBytes;
        internal LoginSuccessFrames(LoginSuccessDrawing drawing,Size size,CancellationToken cancel=default)
        {
            this.size=size;
            var preparation=Stopwatch.StartNew();
            int bytes=checked(size.Width*size.Height*4);
            baseline=new byte[bytes];front=new byte[bytes];back=new byte[bytes];cached=new byte[FrameCount][];
            drawing.CopyCleanPixels(baseline);
            byte[] compressed=new byte[BrotliEncoder.GetMaxCompressedLength(bytes)];
            using Bitmap canvas=new(size.Width,size.Height,PixelFormat.Format32bppPArgb);
            canvas.SetResolution(96,96);
            for(int i=0;i<FrameCount;i++)
            {
                cancel.ThrowIfCancellationRequested();
                using(Graphics target=Graphics.FromImage(canvas))drawing.Draw(target,i*1000f/Fps);
                LoginFramePixels.Read(canvas,back);
                LoginFramePixels.Xor(back,baseline);
                if(!BrotliEncoder.TryCompress(back,compressed,out int written,quality:1,window:22))
                    throw new InvalidOperationException("Не удалось сжать кадр анимации.");
                cacheBytes+=written;
                if(cacheBytes>CacheLimit)
                    throw new InvalidOperationException("Недостаточно бюджета памяти для полноразмерной анимации.");
                cached[i]=compressed.AsSpan(0,written).ToArray();
            }
            cancel.ThrowIfCancellationRequested();
            Decode(0,front);
            prepareMs=preparation.Elapsed.TotalMilliseconds;
        }

        // Только для изолированного теста. Проверка полного RGBA-кадра,
        // включая альфу и все пиксели фона.
        internal bool VerifyFrame(LoginSuccessDrawing original,int index)
        {
            if(started||disposed)throw new InvalidOperationException("Проверка допустима только до запуска.");
            if(index<0||index>=FrameCount)throw new ArgumentOutOfRangeException(nameof(index));
            using Bitmap expected=original.Render(index*1000f/Fps);
            byte[] reference=new byte[baseline.Length];
            LoginFramePixels.Read(expected,reference);
            Decode(index,back);
            return reference.AsSpan().SequenceEqual(back);
        }
        internal double PreparationMilliseconds=>prepareMs;
        internal double CompressedMiB=>cacheBytes/1048576d;

        private void Decode(int index,byte[] target)
        {
            if(!BrotliDecoder.TryDecompress(cached[index],target,out int written)||written!=target.Length)
                throw new InvalidDataException("Повреждён кэш кадра.");
            LoginFramePixels.Xor(target,baseline);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BitmapInfo
        {
            internal uint Size;
            internal int Width,Height;
            internal ushort Planes,BitCount;
            internal uint Compression,SizeImage;
            internal int XPelsPerMeter,YPelsPerMeter;
            internal uint ClrUsed,ClrImportant;
        }
        [DllImport("gdi32.dll",ExactSpelling=true)]
        private static extern int SetDIBitsToDevice(IntPtr hdc,int xDest,int yDest,uint width,uint height,
            int xSrc,int ySrc,uint startScan,uint scanLines,IntPtr bits,ref BitmapInfo info,uint usage);

        private void Present(Graphics g)
        {
            // Нативный top-down DIB: одна передача 32-битных пикселей, без
            // GDI+ ресэмплинга, LockBits или альфа-смешивания на UI.
            var info=new BitmapInfo{Size=40,Width=size.Width,Height=-size.Height,Planes=1,BitCount=32,
                SizeImage=(uint)front.Length};
            int copied=0;
            if(OperatingSystem.IsWindows())
            {
                GCHandle pin=GCHandle.Alloc(front,GCHandleType.Pinned);
                try
                {
                    IntPtr hdc=g.GetHdc();
                    try
                    {
                        copied=SetDIBitsToDevice(hdc,0,0,(uint)size.Width,(uint)size.Height,
                            0,0,0,(uint)size.Height,pin.AddrOfPinnedObject(),ref info,0);
                    }
                    finally{g.ReleaseHdc(hdc);}
                }
                finally{pin.Free();}
            }
            // Запасной путь для несовместимого драйвера; разрешение то же.
            if(copied<=0)
            {
                nativeFallbacks++;
                using var bitmap=new Bitmap(size.Width,size.Height,PixelFormat.Format32bppPArgb);
                bitmap.SetResolution(96,96);
                LoginFramePixels.Write(bitmap,front);
                var state=g.Save();
                try
                {
                    g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                    g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.None;
                    g.DrawImage(bitmap,new Rectangle(Point.Empty,size),0,0,size.Width,size.Height,GraphicsUnit.Pixel);
                }
                finally{g.Restore(state);}
            }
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
                long begin=Stopwatch.GetTimestamp();
                Present(g);
                double presentMs=Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
                if(painted==published)return;
                presentTimes.Add(presentMs);
                if(painted<0)firstPaint=playback.Elapsed.TotalMilliseconds;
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
            lock(gate)
            {
                if(disposed||failed)return null;
                Bitmap result=new(size.Width,size.Height,PixelFormat.Format32bppPArgb);
                try{result.SetResolution(96,96);LoginFramePixels.Write(result,front);return result;}
                catch{result.Dispose();throw;}
            }
        }
        private void Release()
        {
            if(released)return;
            released=true;
            // Кадры с полями авторизации остаются только в памяти.
            // Отчёт не содержит логинов, кодов, паролей или изображений.
            var report=new
            {
                version="prepared-frames-v2-native",width=size.Width,height=size.Height,
                targetFps=Fps,expectedFrames=FrameCount,paintedFrames=paintCount,skippedFrames=skipped,
                preparationMs=prepareMs,compressedMiB=cacheBytes/1048576d,
                utc=DateTimeOffset.UtcNow,
                playbackMs=lastPaint-firstPaint,decodeP95Ms=P95(decodeTimes),paintGapP95Ms=P95(paintGaps),
                presentP95Ms=P95(presentTimes),nativeFallbacks,
                measuredPaintFps=lastPaint>firstPaint?(paintCount-1)*1000d/(lastPaint-firstPaint):0,
                maxPaintGapMs=paintGaps.Count==0?0:paintGaps.Max(),completed=painted==FrameCount-1&&!failed
            };
            bool writeReport=started;
            _=Task.Run(()=>
            {
                Array.Clear(baseline);Array.Clear(front);Array.Clear(back);
                foreach(byte[] frame in cached)if(frame!=null)Array.Clear(frame);
                if(!writeReport)return;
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
