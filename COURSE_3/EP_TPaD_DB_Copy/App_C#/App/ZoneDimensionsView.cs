using System.Drawing.Drawing2D;
namespace LP_PopovD_App
{
    internal sealed class ZoneDimensionsView:Control
    {
        private readonly int zones;
        internal ZoneDimensionsView(int zones)
        {
            this.zones=zones;Height=280;TabStop=false;AccessibleName="Масштабная схема тренировочных зон";
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;g.Clear(IceDetailsPage.Background);g.SmoothingMode=SmoothingMode.AntiAlias;
            var sizes=new List<(int Number,int Length)>();if((zones&1)!=0)sizes.Add((1,6));if((zones&2)!=0)sizes.Add((2,10));
            if(sizes.Count==0||Width<100||Height<100)return;
            float cell=Width/(float)sizes.Count;
            float scale=Math.Min((cell-90)/sizes.Max(z=>z.Length),(Height-110)/4f);
            if(scale<=0)return;
            using var fill=new SolidBrush(Color.FromArgb(177,223,242));
            using var border=new Pen(Color.FromArgb(58,146,205),2);
            using var dim=new Pen(IceDetailsPage.Muted,1.5f){StartCap=LineCap.ArrowAnchor,EndCap=LineCap.ArrowAnchor};
            using var font=new Font(RinkTypography.FamilyName,15,FontStyle.Bold,GraphicsUnit.Pixel);
            var flags=TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter;
            for(int i=0;i<sizes.Count;i++)
            {
                var zone=sizes[i];float w=zone.Length*scale,h=4*scale,x=cell*i+(cell-w)/2+10,y=50+(Height-110-h)/2;
                g.FillRectangle(fill,x,y,w,h);g.DrawRectangle(border,x,y,w,h);
                g.DrawLine(dim,x,y-10,x+w,y-10);g.DrawLine(dim,x-10,y,x-10,y+h);
                TextRenderer.DrawText(g,zone.Length+" "+UiLanguage.T("м"),font,Rectangle.Round(new RectangleF(x,y-38,w,24)),IceDetailsPage.Ink,flags);
                TextRenderer.DrawText(g,"4 "+UiLanguage.T("м"),font,Rectangle.Round(new RectangleF(x-46,y,32,h)),IceDetailsPage.Ink,flags);
                TextRenderer.DrawText(g,UiLanguage.T("Зона")+" "+zone.Number+" · "+zone.Length*4+" "+UiLanguage.T("м²"),font,Rectangle.Round(new RectangleF(x,y,w,h)),Color.FromArgb(12,34,57),flags);
            }
            TextRenderer.DrawText(g,UiLanguage.T("Схема в масштабе · вид сверху"),font,new Rectangle(0,Height-30,Width,25),IceDetailsPage.Muted,flags);
        }
    }
}
