using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
namespace LP_PopovD_App
{
    internal static class PhotoCutout
    {
        internal static Bitmap Extract(Image source,string kind,int variant)
        {
            float ratio=Math.Min(1,768f/Math.Max(source.Width,source.Height));
            int w=Math.Max(1,(int)(source.Width*ratio)),h=Math.Max(1,(int)(source.Height*ratio));
            using var bitmap=new Bitmap(w,h,PixelFormat.Format32bppArgb);
            using(var g=Graphics.FromImage(bitmap)){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(source,0,0,w,h);}
            // Remove only neutral, light pixels connected to the outside.
            // White logos and highlights inside the subject are preserved.
            var seen=new bool[w*h];var queue=new Queue<int>();
            bool Background(Color c)=>c.A<20||(Math.Min(c.R,Math.Min(c.G,c.B))>kindThreshold()&&Math.Max(c.R,Math.Max(c.G,c.B))-Math.Min(c.R,Math.Min(c.G,c.B))<35);
            int kindThreshold()=>kind=="ball"?218:205;
            void Seed(int x,int y)
            {
                int i=y*w+x;if(seen[i])return;
                var c=bitmap.GetPixel(x,y);
                if(!Background(c))return;
                seen[i]=true;queue.Enqueue(i);
            }
            for(int x=0;x<w;x++){Seed(x,0);Seed(x,h-1);}
            for(int y=0;y<h;y++){Seed(0,y);Seed(w-1,y);}
            while(queue.TryDequeue(out int i))
            {
                int x=i%w,y=i/w;bitmap.SetPixel(x,y,Color.Transparent);
                if(x>0)Seed(x-1,y);if(x+1<w)Seed(x+1,y);if(y>0)Seed(x,y-1);if(y+1<h)Seed(x,y+1);
            }
            // The chosen ball catalogue images are centered spheres. A
            // silhouette mask removes their neutral shadows outside the sphere.
            if(kind=="ball")
            {
                float cx=w*.5f,cy=h*(variant==1?.5f:.47f),r=Math.Min(w,h)*(variant==1?.158f:.229f);
                for(int y=0;y<h;y++)for(int x=0;x<w;x++)
                {
                    float d=MathF.Sqrt((x-cx)*(x-cx)+(y-cy)*(y-cy));
                    if(d>r+1)bitmap.SetPixel(x,y,Color.Transparent);
                    else if(d>r-1){var c=bitmap.GetPixel(x,y);bitmap.SetPixel(x,y,Color.FromArgb((int)(c.A*Math.Clamp((r+1-d)/2,0,1)),c));}
                }
            }
            int left=w,top=h,right=-1,bottom=-1;
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)if(bitmap.GetPixel(x,y).A>20){left=Math.Min(left,x);top=Math.Min(top,y);right=Math.Max(right,x);bottom=Math.Max(bottom,y);}
            if(right<left||bottom<top)throw new InvalidDataException("Empty cutout");
            return bitmap.Clone(Rectangle.FromLTRB(left,top,right+1,bottom+1),PixelFormat.Format32bppArgb);
        }
    }
}
