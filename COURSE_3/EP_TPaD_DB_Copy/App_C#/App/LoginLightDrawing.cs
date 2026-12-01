using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace LP_PopovD_App
{
    internal sealed class LoginLightDrawing : IDisposable
    {
        private readonly record struct Ray(float Angle, float Length, float Width, float Opacity, float Cos, float Sin);
        private readonly Ray[] rays = new Ray[17];
        private readonly Bitmap shaft = CreateShaft();
        // Высокоточная таблица исходного профиля; не зависит от логина или размера окна.
        private const int LutWidth=1024, LutHeight=256;
        private static readonly byte[] profile=BuildProfile();
        private static readonly int[] colors=BuildColors();
        private Bitmap? layer;
        private byte[] coverage=Array.Empty<byte>();
        private int[] pixels=Array.Empty<int>();

        internal LoginLightDrawing()
        {
            Random random = new(7214);
            for (int i = 0; i < rays.Length; i++)
            {
                float angle = (i + random.NextSingle() * .78f) * 360f / rays.Length;
                float length = i % 4 == 0 ? 1050 : 400 + 490 * random.NextSingle();
                float radians=angle*MathF.PI/180f;
                rays[i] = new Ray(angle, length, 24 + 45 * random.NextSingle(),
                    .17f + .13f * random.NextSingle(),MathF.Cos(radians),MathF.Sin(radians));
            }
        }

        // Один профиль рассеяния для всех лучей. Свет сходит к нулю как вдоль луча,
        // так и поперёк него, поэтому у пучка нет видимого штриха или резкого конца.
        private static Bitmap CreateShaft()
        {
            const int width = 256, height = 64;
            int[] pixels = new int[width * height];
            Color tint = RinkDrawing.IceLight;
            for (int x = 0; x < width; x++)
            {
                float u = x / (float)(width - 1);
                float along = SnowDrawing.Smooth(u / .035f) * (1 - u) * (1 - u);
                float spread = .09f + .91f * MathF.Sqrt(u);
                for (int y = 0; y < height; y++)
                {
                    float offset = (2f * y / (height - 1) - 1) / spread;
                    float across = Math.Max(0, 1 - offset * offset);
                    int a = (int)(255 * along * across * across);
                    pixels[y * width + x] = a << 24 | (tint.R * a / 255) << 16 |
                        (tint.G * a / 255) << 8 | tint.B * a / 255;
                }
            }
            Bitmap image = new(width, height, PixelFormat.Format32bppPArgb);
            image.SetResolution(96, 96);
            BitmapData data = image.LockBits(new Rectangle(0, 0, width, height),
                ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
            try { Marshal.Copy(pixels, 0, data.Scan0, pixels.Length); }
            finally { image.UnlockBits(data); }
            return image;
        }

        // Эталонный старый путь для проверки внешнего вида и сравнения времени.
        internal void DrawReference(Graphics g, PointF center, float strength, float extension, ImageAttributes opacity)
        {
            ColorMatrix fade = new();
            foreach (Ray ray in rays)
            {
                GraphicsState state = g.Save();
                g.TranslateTransform(center.X, center.Y);
                g.RotateTransform(ray.Angle);
                g.ScaleTransform(ray.Length * extension / shaft.Width, ray.Width / shaft.Height);
                fade.Matrix33 = ray.Opacity * strength;
                opacity.SetColorMatrix(fade);
                g.DrawImage(shaft, new Rectangle(0, -shaft.Height / 2, shaft.Width, shaft.Height),
                    0, 0, shaft.Width, shaft.Height, GraphicsUnit.Pixel, opacity);
                g.Restore(state);
            }
        }


        private static byte[] BuildProfile()
        {
            // Интерполяция именно исходной 256x64 текстуры. Запас дискретизации
            // в 4 раза исключает заметную ступенчатость мягкого профиля.
            using Bitmap source=CreateShaft();
            using Bitmap enlarged=new(LutWidth,LutHeight,PixelFormat.Format32bppPArgb);
            using (Graphics g=Graphics.FromImage(enlarged))
            {
                g.CompositingMode=CompositingMode.SourceCopy;
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode=PixelOffsetMode.HighQuality;
                g.DrawImage(source,new Rectangle(0,0,LutWidth,LutHeight),0,0,source.Width,source.Height,GraphicsUnit.Pixel);
            }
            byte[] alpha=new byte[LutWidth*LutHeight];
            int[] row=new int[LutWidth];
            BitmapData data=enlarged.LockBits(new Rectangle(Point.Empty,enlarged.Size),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
            try
            {
                for(int y=0;y<LutHeight;y++)
                {
                    Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),row,0,row.Length);
                    for(int x=0;x<LutWidth;x++)alpha[y*LutWidth+x]=(byte)((uint)row[x]>>24);
                }
            }
            finally{enlarged.UnlockBits(data);}
            return alpha;
        }

        private static int[] BuildColors()
        {
            Color c=RinkDrawing.IceLight;
            var result=new int[256];
            for(int a=0;a<256;a++)
                result[a]=(a<<24)|(c.R*a/255<<16)|(c.G*a/255<<8)|c.B*a/255;
            return result;
        }

        internal void Prepare(Size size) => EnsureLayer(size);

        private void EnsureLayer(Size size)
        {
            if(layer?.Size==size)return;
            layer?.Dispose();layer=null;
            coverage=new byte[checked(size.Width*size.Height)];
            pixels=new int[coverage.Length];
            layer=new Bitmap(size.Width,size.Height,PixelFormat.Format32bppPArgb);
            layer.SetResolution(96,96);
        }

        // Пересечение горизонтальной строки с полосой в локальных координатах луча.
        private static bool ClipAxis(float slope,float offset,float min,float max,ref float lo,ref float hi)
        {
            if(MathF.Abs(slope)<.000001f)return offset>=min&&offset<=max;
            float a=(min-offset)/slope,b=(max-offset)/slope;
            lo=MathF.Max(lo,MathF.Min(a,b));hi=MathF.Min(hi,MathF.Max(a,b));
            return lo<=hi;
        }

        private void Rasterize(Size displaySize,RectangleF canvas,PointF center,float strength,float extension)
        {
            EnsureLayer(displaySize);
            Array.Clear(coverage);
            int w=displaySize.Width,h=displaySize.Height;
            float scale=canvas.Width/1600f;
            float cx=canvas.X+center.X*scale,cy=canvas.Y+center.Y*scale;
            Span<byte> fade=stackalloc byte[256];
            foreach(Ray ray in rays)
            {
                float c=ray.Cos,s=ray.Sin,len=ray.Length*extension*scale,half=ray.Width*scale/2f;
                if(len<=0||half<=0)continue;
                for(int k=0;k<256;k++)fade[k]=(byte)Math.Clamp((int)(k*ray.Opacity*strength+.5f),0,255);
                float yEnd=len*s,ySpread=MathF.Abs(c)*half;
                int y0=Math.Max(0,(int)MathF.Ceiling(cy+MathF.Min(0,yEnd)-ySpread-.5f));
                int y1=Math.Min(h-1,(int)MathF.Floor(cy+MathF.Max(0,yEnd)+ySpread-.5f));
                float uScale=LutWidth/len,vScale=LutHeight/(2*half);
                float du=c*uScale,dv=-s*vScale;
                for(int y=y0;y<=y1;y++)
                {
                    float dy=y+.5f-cy;
                    float lo=-cx+.5f,hi=w-.5f-cx;
                    if(!ClipAxis(c,dy*s,0,len,ref lo,ref hi)||
                        !ClipAxis(-s,dy*c,-half,half,ref lo,ref hi))continue;
                    int x0=Math.Max(0,(int)MathF.Ceiling(lo+cx-.5f));
                    int x1=Math.Min(w-1,(int)MathF.Floor(hi+cx-.5f));
                    float dx=x0+.5f-cx;
                    float u=(dx*c+dy*s)*uScale;
                    float v=(-dx*s+dy*c+half)*vScale;
                    int i=y*w+x0;
                    for(int x=x0;x<=x1;x++,i++,u+=du,v+=dv)
                    {
                        int tx=Math.Clamp((int)u,0,LutWidth-1),ty=Math.Clamp((int)v,0,LutHeight-1);
                        int a=fade[profile[ty*LutWidth+tx]];
                        if(a!=0)coverage[i]=(byte)(a+((255-a)*coverage[i]+127)/255);
                    }
                }
            }
        }

        internal void PrepareAlpha(Size displaySize,RectangleF canvas,PointF center,float strength,float extension,byte[] target)
        {
            Rasterize(displaySize,canvas,center,strength,extension);
            coverage.AsSpan().CopyTo(target);
        }

        internal void Draw(Graphics g,Size displaySize,RectangleF canvas,PointF center,float strength,float extension,
            LoginEffectsCache? cache=null,int frame=0)
        {
            if(strength<=.001f)return;
            EnsureLayer(displaySize);
            if(cache==null||!cache.TryLight(frame,coverage))
                Rasterize(displaySize,canvas,center,strength,extension);
            int w=displaySize.Width,h=displaySize.Height;
            // All rays share one tint. Composite the cached native alpha layer.
            for(int i=0;i<pixels.Length;i++)pixels[i]=colors[coverage[i]];
            BitmapData data=layer!.LockBits(new Rectangle(Point.Empty,displaySize),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
            try
            {
                if(data.Stride==w*4)Marshal.Copy(pixels,0,data.Scan0,pixels.Length);
                else for(int y=0;y<h;y++)Marshal.Copy(pixels,y*w,IntPtr.Add(data.Scan0,y*data.Stride),w);
            }
            finally{layer.UnlockBits(data);}
            GraphicsState state=g.Save();
            try
            {
                g.ResetTransform();
                g.CompositingMode=CompositingMode.SourceOver;
                g.InterpolationMode=InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode=PixelOffsetMode.None;
                g.DrawImage(layer,new Rectangle(Point.Empty,displaySize),0,0,w,h,GraphicsUnit.Pixel);
            }
            finally{g.Restore(state);}
        }

        public void Dispose()
        {
            shaft.Dispose();layer?.Dispose();layer=null;
        }
    }
}
