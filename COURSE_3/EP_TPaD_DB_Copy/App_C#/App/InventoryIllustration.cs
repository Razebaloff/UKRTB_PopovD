using System.Drawing.Drawing2D;

namespace LP_PopovD_App
{
    internal sealed class InventoryIllustration:Control
    {
        private readonly string kind;
        private readonly int variant;
        internal InventoryIllustration(string kind,int variant)
        {
            this.kind=kind;this.variant=variant;Height=260;TabStop=false;
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
            AccessibleName="Схематическое изображение спортивного инвентаря";
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;g.Clear(IceDetailsPage.Surface);g.SmoothingMode=SmoothingMode.AntiAlias;
            float scale=Math.Min(Width/360f,Height/260f);
            if(scale<=0)return;
            g.TranslateTransform((Width-360*scale)/2,(Height-260*scale)/2);g.ScaleTransform(scale,scale);
            using(var shadow=new SolidBrush(Color.FromArgb(55,0,0,0)))g.FillEllipse(shadow,65,215,230,25);
            if(kind=="cone")
            {
                float height=new[]{182f,148f,115f}[variant];
                using var baseFill=new SolidBrush(Color.FromArgb(189,81,18));
                g.FillEllipse(baseFill,68,198,224,31);
                using var body=new GraphicsPath();
                body.AddPolygon(new[]{new PointF(86,207),new PointF(165,211-height),new PointF(195,211-height),new PointF(274,207)});
                using var orange=new LinearGradientBrush(new RectangleF(85,26,190,190),Color.FromArgb(255,199,72),Color.FromArgb(193,66,8),0f);
                g.FillPath(orange,body);
                using var rim=new SolidBrush(Color.FromArgb(250,156,40));g.FillEllipse(rim,86,191,188,29);
                using var cap=new SolidBrush(Color.FromArgb(255,190,78));g.FillEllipse(cap,165,204-height,30,10);
            }
            else if(kind=="puck")
            {
                bool small=variant>=3;int type=variant%3;
                float w=small?175:235,x=(360-w)/2;
                Color top=type==1?Color.FromArgb(226,116,43):type==2?Color.FromArgb(47,126,207):Color.FromArgb(50,53,60);
                using var side=new LinearGradientBrush(new RectangleF(x,92,w,115),ControlPaint.Dark(top),top,0f);
                g.FillRectangle(side,x,113,w,63);g.FillEllipse(side,x,145,w,60);
                using var texture=new Pen(Color.FromArgb(75,255,255,255),1);
                for(float i=x+6;i<x+w-5;i+=7)g.DrawLine(texture,i,145,i,175);
                using var face=new SolidBrush(top);g.FillEllipse(face,x,82,w,78);
                using var edge=new Pen(Color.FromArgb(170,190,200),2);g.DrawEllipse(edge,x+1,83,w-2,76);
            }
            else
            {
                var bounds=new RectangleF(100,45,160,160);
                using var path=new GraphicsPath();path.AddEllipse(bounds);
                using var gradient=new PathGradientBrush(path){CenterPoint=new PointF(145,83),
                    CenterColor=variant==1?Color.White:Color.FromArgb(251,218,156),
                    SurroundColors=new[]{variant==1?Color.FromArgb(62,77,91):Color.FromArgb(126,72,35)}};
                g.FillPath(gradient,path);
                if(variant==0)
                {
                    var state=g.Save();g.SetClip(path);
                    using var grain=new Pen(Color.FromArgb(80,125,75,32),1.6f);
                    for(int i=0;i<7;i++)g.DrawBezier(grain,95,65+i*20,145,35+i*20,207,110+i*20,265,68+i*20);
                    g.Restore(state);
                }
            }
        }
    }
}
