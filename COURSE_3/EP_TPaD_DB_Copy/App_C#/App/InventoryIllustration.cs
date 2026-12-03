using System.Drawing.Drawing2D;
namespace LP_PopovD_App
{
    // All catalogue example cutouts are prepared before building the app.
    internal sealed class InventoryIllustration:Control
    {
        private readonly Bitmap? photo;
        private readonly string source;
        internal InventoryIllustration(string kind,int variant)
        {
            string key=kind=="cone"?"cone":kind=="puck"?"puck"+(variant%3):"ball"+variant;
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
            if(photo!=null)
            {
                float scale=Math.Min(box.Width/(float)photo.Width,box.Height/(float)photo.Height);
                var dest=new RectangleF(box.X+(box.Width-photo.Width*scale)/2,box.Y+(box.Height-photo.Height*scale)/2,photo.Width*scale,photo.Height*scale);
                e.Graphics.InterpolationMode=InterpolationMode.HighQualityBicubic;
                e.Graphics.DrawImage(photo,dest);
            }
            else TextRenderer.DrawText(e.Graphics,"Локальная фотография не установлена. Проверьте комплект Media.",Font,box,IceDetailsPage.Muted,TextFormatFlags.WordBreak|TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(e.Graphics,"Фото-пример: "+source,Font,new Rectangle(5,Height-34,Math.Max(1,Width-10),30),IceDetailsPage.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis);
        }
        protected override void Dispose(bool disposing){if(disposing)photo?.Dispose();base.Dispose(disposing);}
    }
}
