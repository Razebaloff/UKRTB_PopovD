using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
namespace LP_PopovD_App
{
    internal sealed class RentalRulePreview:Control
    {
        private static readonly string[] Captions={"Тренировка с инвентарём","Бережное использование оборудования","Занятие в своей зоне","Общие помещения","Услуги тренера оплачиваются отдельно","Дополнительные участники · 250 ₽","Доступ только участникам тренировки","Менее 24 часов · расчёт 20%"};
        private readonly int kind;
        private readonly System.Windows.Forms.Timer timer=new(){Interval=50};
        private readonly System.Diagnostics.Stopwatch clock=new();
        private Image? clip;
        private Stream? clipStream;
        private FrameDimension? dimension;
        private int frameCount,frame=-1;
        private bool playing;
        internal RentalRulePreview(int kind)
        {
            this.kind=Math.Clamp(kind,0,Captions.Length-1);Height=310;
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
            // Embedded real motion footage, automatic playback while the page is visible.
            clipStream=typeof(RentalRulePreview).Assembly.GetManifestResourceStream("LP_PopovD_App.Media.rule"+this.kind+".gif");
            if(clipStream!=null)
            {
                try{clip=Image.FromStream(clipStream);dimension=new FrameDimension(clip.FrameDimensionsList[0]);frameCount=clip.GetFrameCount(dimension);}
                catch(ArgumentException){clip?.Dispose();clip=null;clipStream.Dispose();clipStream=null;}
            }
            timer.Tick+=(_,_)=>
            {
                if(!Visible||!playing){Stop();return;}
                // Do not decode frames outside the visible scroll viewport.
                if(IsInViewport())Invalidate();
            };
        }
        protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);if(Visible)Start();}
        protected override void OnVisibleChanged(EventArgs e){base.OnVisibleChanged(e);if(IsHandleCreated&&Visible)Start();else Stop();}
        protected override void OnHandleDestroyed(EventArgs e){Stop();base.OnHandleDestroyed(e);}
        private bool IsInViewport()
        {
            var bounds=RectangleToScreen(ClientRectangle);
            for(Control? p=Parent;p!=null;p=p.Parent)
            {
                if(!p.Visible)return false;
                bounds=Rectangle.Intersect(bounds,p.RectangleToScreen(p.ClientRectangle));
                if(bounds.IsEmpty)return false;
            }
            return true;
        }
        internal void Start()
        {
            if(playing)return;
            playing=true;clock.Restart();frame=-1;
            if(clip!=null&&frameCount>1)timer.Start();
            Invalidate();
        }
        internal void Stop()
        {
            if(!playing)return;
            playing=false;timer.Stop();clock.Stop();Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;g.Clear(IceDetailsPage.Background);
            if(Width<4||Height<4)return;
            if(clip!=null&&dimension!=null&&frameCount>0)
            {
                int next=playing?(int)(clock.ElapsedMilliseconds/50%frameCount):Math.Max(0,frame);
                if(next!=frame){clip.SelectActiveFrame(dimension,next);frame=next;}
                var r=new Rectangle(0,0,Width,Math.Max(1,Height-32));
                float scale=Math.Min(r.Width/(float)clip.Width,r.Height/(float)clip.Height);
                float w=clip.Width*scale,h=clip.Height*scale;
                g.InterpolationMode=InterpolationMode.HighQualityBilinear;
                g.DrawImage(clip,new RectangleF((Width-w)/2,(r.Height-h)/2,w,h));
            }
            else TextRenderer.DrawText(g,UiLanguage.T("Локальный видеоролик не установлен"),Font,new Rectangle(4,4,Math.Max(1,Width-8),Math.Max(1,Height-32)),IceDetailsPage.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak);
            TextRenderer.DrawText(g,UiLanguage.T(Captions[kind]),Font,new Rectangle(12,Height-30,Math.Max(1,Width-24),28),IceDetailsPage.Ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis);
        }
        protected override void Dispose(bool disposing)
        {if(disposing){Stop();timer.Dispose();clip?.Dispose();clipStream?.Dispose();}base.Dispose(disposing);}
    }
}
