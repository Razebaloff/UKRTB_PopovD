using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Text.Json;

namespace LP_PopovD_App
{
    internal static class LoginRenderBenchmark
    {
        internal static void RunPrepared(string path,int width)
        {
            if(width<640||width>3840)throw new ArgumentOutOfRangeException(nameof(width));
            Size size=new(width,width*9/16);
            var results=new List<object>();
            bool all=true;
            foreach(bool registration in new[]{false,true})
            {
                var screen=registration?AppScreen.Registration:AppScreen.Login;
                Bitmap before=new(size.Width,size.Height,PixelFormat.Format32bppPArgb);
                Bitmap clean=new(size.Width,size.Height,PixelFormat.Format32bppPArgb);
                before.SetResolution(96,96);clean.SetResolution(96,96);
                using(Graphics g=Graphics.FromImage(before))SceneDrawing.Draw(g,size,screen,includeControls:true,codeRequested:true);
                using(Graphics g=Graphics.FromImage(clean))SceneDrawing.Draw(g,size,screen,authPanels:false);
                using var effect=new LoginSuccessDrawing(size,before,clean,"Тестовый_логин",registration);
                using var frames=new LoginSuccessFrames(effect,size);
                int[] indexes={0,1,25,52,72,93,112,130,156};
                bool exact=indexes.All(i=>frames.VerifyFrame(effect,i));
                all&=exact;
                results.Add(new{registration,exact,checkedFrames=indexes.Length,preparationMs=frames.PreparationMilliseconds,compressedMiB=frames.CompressedMiB});
            }
            File.WriteAllText(path,JsonSerializer.Serialize(new{width=size.Width,height=size.Height,all,results},new JsonSerializerOptions{WriteIndented=true}));
            if(!all)throw new InvalidDataException("Проверка точного восстановления кадра не пройдена.");
        }

        internal static void Run(string path,int width)
        {
            if(width<640||width>3840)throw new ArgumentOutOfRangeException(nameof(width));
            Size size=new(width,width*9/16);
            var results=new List<object>();
            foreach(bool registration in new[]{false,true})
            {
                var screen=registration?AppScreen.Registration:AppScreen.Login;
                Bitmap before=new(size.Width,size.Height,PixelFormat.Format32bppPArgb);
                Bitmap clean=new(size.Width,size.Height,PixelFormat.Format32bppPArgb);
                before.SetResolution(96,96);clean.SetResolution(96,96);
                using(Graphics g=Graphics.FromImage(before))SceneDrawing.Draw(g,size,screen,includeControls:true,codeRequested:true);
                using(Graphics g=Graphics.FromImage(clean))SceneDrawing.Draw(g,size,screen,authPanels:false);
                using var effect=new LoginSuccessDrawing(size,before,clean,"Хоккеист_2026",registration);
                using Bitmap frame=new(size.Width,size.Height,PixelFormat.Format32bppPArgb);
                frame.SetResolution(96,96);
                using Graphics target=Graphics.FromImage(frame);
                // Прогрев JIT, ресурсов и нового нативного светового слоя.
                effect.Draw(target,1200);effect.Draw(target,1900);
                var times=new List<double>();
                var lightTimes=new List<double>();
                for(int i=0;i<=156;i++)
                {
                    float time=i*1000f/60f;
                    long start=Stopwatch.GetTimestamp();
                    effect.Draw(target,time);
                    double ms=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                    times.Add(ms);
                    if(time>=860&&time<=1860)lightTimes.Add(ms);
                }
                static object Stats(List<double> values)
                {
                    values.Sort();
                    return new {count=values.Count,meanMs=values.Average(),p95Ms=values[(int)Math.Ceiling(values.Count*.95)-1],maxMs=values[^1],overBudget=values.Count(x=>x>1000d/60d)};
                }
                results.Add(new {registration,allFrames=Stats(times),lightPhase=Stats(lightTimes)});
            }
            File.WriteAllText(path,JsonSerializer.Serialize(new{width=size.Width,height=size.Height,results},new JsonSerializerOptions{WriteIndented=true}));
        }
    }
}
