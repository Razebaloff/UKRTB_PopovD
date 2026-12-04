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
            // Load local embedded media only. No HTTP, no relayout on hover.
            clipStream=typeof(RentalRulePreview).Assembly.GetManifestResourceStream("LP_PopovD_App.Media.rule"+this.kind+".gif");
            if(clipStream!=null)
            {
                try{clip=Image.FromStream(clipStream);dimension=new FrameDimension(clip.FrameDimensionsList[0]);frameCount=clip.GetFrameCount(dimension);}
                catch(ArgumentException){clip?.Dispose();clip=null;clipStream.Dispose();clipStream=null;}
            }
            timer.Tick+=(_,_)=>{if(Visible&&playing)Invalidate();else Stop();};
        }
        internal void Start()
        {
            if(playing)return;
            playing=true;clock.Restart();frame=-1;
            timer.Start();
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
            if(playing&&clip!=null&&dimension!=null&&frameCount>1)
            {
                int next=(int)(clock.ElapsedMilliseconds/50%frameCount);
                if(next!=frame){clip.SelectActiveFrame(dimension,next);frame=next;}
                var r=new Rectangle(0,0,Width,Math.Max(1,Height-162));
                float scale=Math.Min(r.Width/(float)clip.Width,r.Height/(float)clip.Height);
                float w=clip.Width*scale,h=clip.Height*scale;
                g.InterpolationMode=InterpolationMode.HighQualityBilinear;
                g.DrawImage(clip,new RectangleF((Width-w)/2,(r.Height-h)/2,w,h));
            }
            else TextRenderer.DrawText(g,clip==null?"Локальный видеоролик не установлен":"Наведите курсор для просмотра видеопримера",Font,new Rectangle(4,4,Math.Max(1,Width-8),Math.Max(1,Height-162)),IceDetailsPage.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak);
            RentalRuleDiagram.Draw(g,new Rectangle(8,Height-156,Math.Max(1,Width-16),120),kind,playing?clock.Elapsed.TotalSeconds:0,Font);
            TextRenderer.DrawText(g,Captions[kind],Font,new Rectangle(12,Height-30,Math.Max(1,Width-24),28),IceDetailsPage.Ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis);
        }
        protected override void Dispose(bool disposing)
        {if(disposing){Stop();timer.Dispose();clip?.Dispose();clipStream?.Dispose();}base.Dispose(disposing);}
    }
}
