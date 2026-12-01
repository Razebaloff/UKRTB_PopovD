using System.Diagnostics;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace LP_PopovD_App
{
    // Native 32-bit pixel transfer without image scaling.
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

    // Bounded live player shared by login, camera and verification transitions.
    // No compressed full frames, no full-animation preparation and no renderer on UI.
    internal sealed class LoginSuccessFrames : IDisposable
    {
        private const int Fps=60;
        private readonly object gate=new();
        private readonly Size size;
        private readonly int duration,lastIndex;
        private readonly Action<Graphics,float> render;
        private readonly IDisposable owner;
        private readonly string reportName;
        private readonly Bitmap canvas;
        private byte[] front,back;
        private bool started,running,disposed,released,failed,finishSoon;
        private int published,painted=-1,paintCount,skipped,nativeFallbacks;
        private readonly List<double> renderTimes=new(160),paintGaps=new(160),presentTimes=new(160);
        private readonly Stopwatch playback=new();
        private double lastPaint,firstPaint,prepareMs;

        internal LoginSuccessFrames(LoginSuccessDrawing drawing,Size size)
            : this(size,LoginSuccessDrawing.DurationMilliseconds,drawing.Draw,drawing,"login-playback") {}

        internal LoginSuccessFrames(Size size,int duration,Action<Graphics,float> render,IDisposable owner,string reportName)
        {
            this.size=size;this.duration=duration;this.render=render;this.owner=owner;this.reportName=reportName;
            lastIndex=(int)Math.Ceiling(duration*Fps/1000d);
            var preparation=Stopwatch.StartNew();
            int bytes=checked(size.Width*size.Height*4);
            front=new byte[bytes];back=new byte[bytes];
            canvas=new Bitmap(size.Width,size.Height,PixelFormat.Format32bppPArgb);
            try
            {
                canvas.SetResolution(96,96);
                RenderInto(0,front);
                prepareMs=preparation.Elapsed.TotalMilliseconds;
            }
            catch{canvas.Dispose();throw;}
        }

        private void RenderInto(int index,byte[] target)
        {
            float ms=Math.Min(duration,index*1000f/Fps);
            using(Graphics g=Graphics.FromImage(canvas))render(g,ms);
            LoginFramePixels.Read(canvas,target);
        }
        internal double PreparationMilliseconds=>prepareMs;
        internal double BufferMiB=>3d*front.Length/1048576d;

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


        internal bool Finished { get { lock(gate)return failed||(published==lastIndex&&painted==published); } }
        internal void Start(Action frameReady)
        {
            lock(gate)
            {
                if(started||disposed)return;
                started=running=true;
                playback.Start();
                _=Task.Factory.StartNew(()=>Play(frameReady),CancellationToken.None,
                    TaskCreationOptions.LongRunning,TaskScheduler.Default);
            }
        }
        internal void Request(float milliseconds)
        {
            if(milliseconds<duration)return;
            lock(gate){if(!disposed)finishSoon=true;}
        }

        [DllImport("winmm.dll",ExactSpelling=true)] private static extern uint timeBeginPeriod(uint period);
        [DllImport("winmm.dll",ExactSpelling=true)] private static extern uint timeEndPeriod(uint period);

        private void WaitUntil(double due)
        {
            // Dedicated worker, bounded short spin. The UI never waits here.
            while(true)
            {
                double remaining=due-playback.Elapsed.TotalMilliseconds;
                if(remaining<=0)return;
                if(remaining>2)Thread.Sleep(Math.Max(1,(int)(remaining-1)));
                else if(remaining>.35)Thread.Yield();
                else Thread.SpinWait(32);
            }
        }
        private void Play(Action frameReady)
        {
            bool precise=false;
            try
            {
                precise=OperatingSystem.IsWindows()&&timeBeginPeriod(1)==0;
                int index=1;
                while(index<=lastIndex)
                {
                    bool finish;
                    lock(gate){if(disposed)break;finish=finishSoon;}
                    if(finish)index=lastIndex;
                    else
                    {
                        // Never queue stale work. Use the fixed 60-Hz time grid;
                        // produce the upcoming frame before its presentation deadline.
                        int due=(int)(playback.Elapsed.TotalMilliseconds*Fps/1000);
                        index=Math.Min(lastIndex,Math.Max(index,due));
                    }
                    long start=Stopwatch.GetTimestamp();
                    RenderInto(index,back);
                    double ms=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                    if(!finish)WaitUntil(Math.Min(duration,index*1000d/Fps));
                    lock(gate)
                    {
                        if(disposed)break;
                        renderTimes.Add(ms);
                        (front,back)=(back,front);published=index;
                    }
                    frameReady();
                    index++;
                }
            }
            catch(Exception e)
            {
                Trace.WriteLine("Animation playback: "+e.GetType().Name);
                lock(gate){if(!disposed)failed=true;}
            }
            finally
            {
                if(precise)timeEndPeriod(1);
                lock(gate){running=false;if(disposed)Release();}
            }
        }

        internal void Draw(Graphics g)
        {
            lock(gate)
            {
                if(disposed)return;
                long begin=Stopwatch.GetTimestamp();
                Present(g);
                double elapsed=Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
                if(painted==published)return;
                presentTimes.Add(elapsed);
                double now=playback.Elapsed.TotalMilliseconds;
                if(painted<0)firstPaint=now;
                else
                {
                    skipped+=Math.Max(0,published-painted-1);
                    paintGaps.Add(now-lastPaint);
                }
                lastPaint=now;painted=published;paintCount++;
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
            var report=new
            {
                version="live-layers-v3",width=size.Width,height=size.Height,
                targetFps=Fps,expectedFrames=lastIndex+1,paintedFrames=paintCount,skippedFrames=skipped,
                preparationMs=prepareMs,bufferMiB=BufferMiB,utc=DateTimeOffset.UtcNow,
                playbackMs=lastPaint-firstPaint,renderP95Ms=P95(renderTimes),paintGapP95Ms=P95(paintGaps),
                presentP95Ms=P95(presentTimes),nativeFallbacks,
                measuredPaintFps=lastPaint>firstPaint?(paintCount-1)*1000d/(lastPaint-firstPaint):0,
                maxPaintGapMs=paintGaps.Count==0?0:paintGaps.Max(),completed=painted==lastIndex&&!failed
            };
            bool writeReport=started;
            _=Task.Run(()=>
            {
                try
                {
                    canvas.Dispose();owner.Dispose();
                    Array.Clear(front);Array.Clear(back);
                    if(!writeReport)return;
                    string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LP_PopovD_App","diagnostics");
                    Directory.CreateDirectory(dir);
                    File.WriteAllText(Path.Combine(dir,reportName+".json"),JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true}));
                }
                catch(Exception e){Trace.WriteLine("Animation diagnostics: "+e.GetType().Name);}
            });
        }
        private static double P95(List<double> values)
        {
            if(values.Count==0)return 0;
            values.Sort();return values[(int)Math.Ceiling(values.Count*.95)-1];
        }
        public void Dispose()
        {
            lock(gate){if(disposed)return;disposed=true;if(!running)Release();}
        }
    }

    // A cancellable frame clock for the small dirty-region stick animation.
    // The callback merely requests a coalesced UI paint; no controls are accessed on this thread.
    internal sealed class AnimationFramePulse : IDisposable
    {
        private int stopped,started;
        [DllImport("winmm.dll",ExactSpelling=true)] private static extern uint timeBeginPeriod(uint period);
        [DllImport("winmm.dll",ExactSpelling=true)] private static extern uint timeEndPeriod(uint period);
        internal void Start(Action tick)
        {
            if(Interlocked.Exchange(ref started,1)!=0)return;
            _=Task.Factory.StartNew(()=>
            {
                bool precise=false;
                try
                {
                    precise=OperatingSystem.IsWindows()&&timeBeginPeriod(1)==0;
                    var clock=Stopwatch.StartNew();
                    const double period=1000d/60;
                    double due=0;
                    while(Volatile.Read(ref stopped)==0)
                    {
                        double remaining=due-clock.Elapsed.TotalMilliseconds;
                        if(remaining>2){Thread.Sleep(Math.Max(1,(int)(remaining-1)));continue;}
                        if(remaining>0){Thread.Yield();continue;}
                        tick();
                        due=Math.Max(due+period,(Math.Floor(clock.Elapsed.TotalMilliseconds/period)+1)*period);
                    }
                }
                finally{if(precise)timeEndPeriod(1);}
            },CancellationToken.None,TaskCreationOptions.LongRunning,TaskScheduler.Default);
        }
        public void Dispose()=>Interlocked.Exchange(ref stopped,1);
    }

    internal sealed class AnimationResources : IDisposable
    {
        private readonly IDisposable[] resources;
        internal AnimationResources(params IDisposable[] resources)=>this.resources=resources;
        public void Dispose(){foreach(IDisposable resource in resources)resource.Dispose();}
    }
}
