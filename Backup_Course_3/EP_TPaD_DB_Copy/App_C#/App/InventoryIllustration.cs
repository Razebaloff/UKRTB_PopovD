using System.Drawing.Drawing2D;
namespace LP_PopovD_App
{
    // All catalogue example cutouts are prepared before building the app.
    internal sealed class InventoryIllustration:Control
    {
        private readonly Bitmap? photo;
        private readonly string source,kind;
        private readonly int variant;
        internal InventoryIllustration(string kind,int variant)
        {
            this.kind=kind;this.variant=variant;
            string key=kind=="cone"?"cone":kind=="puck"?"puck"+(variant%3):kind=="ball"?"ball"+variant:"";
            source=key switch{"cone"=>"Cannon Sports / FORZA","puck0"=>"Howies / Rubena","puck1"=>"Winnwell","puck2"=>"Howies / Winnwell","ball0"=>"HockeyShot / Hockey Revolution","ball1"=>"HockeyShot",_=>"Каталог производителя"};
            using var stream=typeof(InventoryIllustration).Assembly.GetManifestResourceStream("LP_PopovD_App.Media."+key+".png");
            if(stream!=null)
            {
                using var image=Image.FromStream(stream,true,true);photo=new Bitmap(image);
            }
            Height=280;TabStop=false;AccessibleName="Фотография-пример: "+source;
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(IceDetailsPage.Background);
            var box=new Rectangle(12,8,Math.Max(1,Width-24),Math.Max(1,Height-45));
            if(kind is "goal" or "goalie"){DrawGoal(e.Graphics,box,kind=="goalie");return;}
            if(photo!=null)
            {
                float scale=Math.Min(box.Width/(float)photo.Width,box.Height/(float)photo.Height);
                if(kind=="cone")scale*=new[]{1f,30f/38f,23f/38f}[Math.Clamp(variant,0,2)];
                var dest=new RectangleF(box.X+(box.Width-photo.Width*scale)/2,kind=="cone"?box.Bottom-photo.Height*scale:box.Y+(box.Height-photo.Height*scale)/2,photo.Width*scale,photo.Height*scale);
                e.Graphics.InterpolationMode=InterpolationMode.HighQualityBicubic;
                e.Graphics.DrawImage(photo,dest);
            }
            else TextRenderer.DrawText(e.Graphics,"Локальная фотография не установлена. Проверьте комплект Media.",Font,box,IceDetailsPage.Muted,TextFormatFlags.WordBreak|TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(e.Graphics,kind=="cone"?UiLanguage.T("Конус")+" · "+new[]{38,30,23}[Math.Clamp(variant,0,2)]+" "+UiLanguage.T("см")+" · "+UiLanguage.T("масштабная иллюстрация"):UiLanguage.T("Фото-пример: ")+source,Font,new Rectangle(5,Height-34,Math.Max(1,Width-10),30),IceDetailsPage.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis);
        }
        private static void DrawGoal(Graphics g,Rectangle bounds,bool goalie)
        {
            float s=Math.Min(bounds.Width/240f,bounds.Height/160f);
            var state=g.Save();
            g.TranslateTransform(bounds.X+(bounds.Width-240*s)/2,bounds.Y+(bounds.Height-160*s)/2);g.ScaleTransform(s,s);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using var net=new Pen(Color.FromArgb(150,220,236,245),1);
            using var frame=new Pen(Color.FromArgb(220,65,58),5){LineJoin=LineJoin.Round};
            var front=new RectangleF(20,25,200,125);
            for(int x=20;x<=220;x+=10)g.DrawLine(net,x,25,x,150);
            for(int y=25;y<=150;y+=10)g.DrawLine(net,20,y,220,y);
            g.DrawRectangle(frame,front.X,front.Y,front.Width,front.Height);
            if(goalie)
            {
                using var pad=new SolidBrush(Color.FromArgb(220,225,230));
                using var jersey=new SolidBrush(Color.FromArgb(32,101,153));
                g.FillEllipse(pad,108,32,24,24);g.FillRectangle(jersey,89,58,62,50);
                g.FillRectangle(pad,86,103,30,45);g.FillRectangle(pad,124,103,30,45);
                g.FillEllipse(pad,63,69,28,30);g.FillEllipse(pad,149,69,28,30);
            }
            g.Restore(state);
        }
        protected override void Dispose(bool disposing){if(disposing)photo?.Dispose();base.Dispose(disposing);}
    }
}
