using System.Drawing.Imaging;
using System.IO.Compression;
using System.Diagnostics;

namespace LP_PopovD_App
{
    // One cache for the currently open auth screen. Contains no login, password,
    // code or captured controls. The producer publishes immutable compressed layers.
    internal sealed class LoginEffectsCache : IDisposable
    {
        private const int Count=157;
        private const long Limit=96L*1024*1024;
        private readonly byte[]?[] weather=new byte[Count][],light=new byte[Count][];
        private readonly CancellationTokenSource cancellation=new();
        private readonly ManualResetEventSlim idle=new(true);
        private readonly Task worker;
        private long bytes;
        private int disposed;
        internal Size Size{get;}
        internal bool Registration{get;}
        internal LoginEffectsCache(Size size,bool registration)
        {
            Size=size;Registration=registration;
            worker=Task.Factory.StartNew(Build,CancellationToken.None,TaskCreationOptions.LongRunning,TaskScheduler.Default);
        }
        private void Build()
        {
            try
            {
                Thread.CurrentThread.Priority=ThreadPriority.BelowNormal;
                var token=cancellation.Token;
                token.ThrowIfCancellationRequested();
                Bitmap initial=new(Size.Width,Size.Height,PixelFormat.Format32bppPArgb);
                Bitmap clean=new(Size.Width,Size.Height,PixelFormat.Format32bppPArgb);
                LoginSuccessDrawing? effect=null;
                try
                {
                    initial.SetResolution(96,96);clean.SetResolution(96,96);
                    effect=new LoginSuccessDrawing(Size,initial,clean,"A",Registration);
                    Size low=effect.WeatherSize;
                    using Bitmap layer=new(low.Width,low.Height,PixelFormat.Format32bppPArgb);
                    layer.SetResolution(96,96);
                    byte[] snow=new byte[checked(low.Width*low.Height*4)];
                    byte[] alpha=new byte[checked(Size.Width*Size.Height)];
                    byte[] compressed=new byte[BrotliEncoder.GetMaxCompressedLength(Math.Max(snow.Length,alpha.Length))];
                    // Prioritize the expensive light phase, then the rest.
                    var order=Enumerable.Range(52,60).Concat(Enumerable.Range(1,51)).Concat(Enumerable.Range(112,18));
                    foreach(int i in order)
                    {
                        idle.Wait(token);
                        token.ThrowIfCancellationRequested();
                        if(bytes>=Limit)break;
                        float ms=i*1000f/60;
                        using(Graphics g=Graphics.FromImage(layer))
                        {
                            g.Clear(Color.Transparent);effect.DrawWeather(g,ms/1000f);
                        }
                        LoginFramePixels.Read(layer,snow);
                        Store(weather,i,snow,compressed);
                        if(effect.PrepareLight(ms,alpha))Store(light,i,alpha,compressed);
                    }
                }
                finally
                {
                    if(effect!=null)effect.Dispose();
                    else{initial.Dispose();clean.Dispose();}
                }
            }
            catch(OperationCanceledException){}
            catch(Exception e){Trace.WriteLine("Independent effect cache: "+e.GetType().Name);}
        }
        private void Store(byte[]?[] frames,int i,byte[] pixels,byte[] scratch)
        {
            if(!BrotliEncoder.TryCompress(pixels,scratch,out int count,quality:1,window:20)||bytes+count>Limit)return;
            byte[] data=scratch.AsSpan(0,count).ToArray();
            bytes+=count;Volatile.Write(ref frames[i],data);
        }
        private static bool TryRead(byte[]?[] frames,int i,byte[] output)
        {
            if((uint)i>=Count)return false;
            byte[]? data=Volatile.Read(ref frames[i]);
            return data!=null&&BrotliDecoder.TryDecompress(data,output,out int n)&&n==output.Length;
        }
        internal bool TryWeather(int index,byte[] target)=>TryRead(weather,index,target);
        internal bool TryLight(int index,byte[] target)=>TryRead(light,index,target);
        internal void Pause(){if(Volatile.Read(ref disposed)==0)idle.Reset();}
        internal void Resume(){if(Volatile.Read(ref disposed)==0)idle.Set();}
        public void Dispose()
        {
            if(Interlocked.Exchange(ref disposed,1)!=0)return;
            cancellation.Cancel();
            // Published immutable entries remain readable by the current player.
            _=worker.ContinueWith(_=>{idle.Dispose();cancellation.Dispose();},TaskScheduler.Default);
        }
    }
}
