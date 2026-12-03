using System.Drawing.Drawing2D;
namespace LP_PopovD_App
{
    internal sealed class RentalRulePreview:Control
    {
        private readonly int kind;
        private readonly System.Windows.Forms.Timer timer=new(){Interval=33};
        private readonly System.Diagnostics.Stopwatch clock=new();
        internal RentalRulePreview(int kind)
        {
            this.kind=kind;Height=130;
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
            timer.Tick+=(_,_)=>{if(Visible)Invalidate();else Stop();};
        }
        internal void Start(){if(timer.Enabled)return;clock.Restart();timer.Start();Invalidate();}
        internal void Stop(){timer.Stop();clock.Stop();}
        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;g.Clear(Color.FromArgb(12,34,57));g.SmoothingMode=SmoothingMode.AntiAlias;
            float scale=Math.Min(Width/460f,Height/130f);if(scale<=0)return;
            g.TranslateTransform((Width-460*scale)/2,(Height-130*scale)/2);g.ScaleTransform(scale,scale);
            float t=(float)(clock.Elapsed.TotalSeconds%3/3),wave=(1-MathF.Cos(t*MathF.PI*2))/2;
            using var blue=new SolidBrush(Color.FromArgb(64,163,221));using var green=new SolidBrush(Color.FromArgb(100,220,172));
            using var red=new SolidBrush(Color.FromArgb(240,110,110));using var white=new SolidBrush(IceDetailsPage.Ink);
            using var pen=new Pen(IceDetailsPage.Muted,2){StartCap=LineCap.Round,EndCap=LineCap.Round};
            using var font=new Font(RinkTypography.FamilyName,16,FontStyle.Bold,GraphicsUnit.Pixel);
            void Label(string value,float x,float y,Brush brush)=>g.DrawString(value,font,brush,x,y);
            void Person(float x,float y,Brush brush){g.FillEllipse(brush,x-8,y,16,16);g.FillRectangle(brush,x-7,y+18,14,24);g.DrawLine(pen,x-3,y+42,x-9,y+52);g.DrawLine(pen,x+3,y+42,x+9,y+52);}
            void Zone(float x,float y,float w,float h){g.DrawRectangle(pen,x,y,w,h);}
            switch(kind)
            {
                case 0:
                case 1:
                    Zone(40,12,380,84);
                    for(int i=0;i<3;i++){float x=145+i*70;g.FillPolygon(blue,new[]{new PointF(x-10,74),new PointF(x,42),new PointF(x+10,74)});}
                    g.FillEllipse(white,65+wave*315,33+12*MathF.Sin(t*12),14,14);
                    Label(kind==0?"Дриблинг и броски":"Естественный износ допустим",115,106,green);
                    break;
                case 2:
                    Zone(50,12,170,84);Zone(240,12,170,84);
                    using(var tint=new SolidBrush(Color.FromArgb(55,100,220,172)))g.FillRectangle(tint,52,14,166,80);
                    Person(82+wave*100,30,green);Label("Своя зона",95,104,green);Label("Другая зона",272,104,red);break;
                case 3:
                    string[] rooms={"Раздевалка","Туалет","Буфет","Зал ожидания"};
                    for(int i=0;i<4;i++){float x=10+i*112;Zone(x,24,106,65);if(i==(int)(t*4))g.FillRectangle(blue,x+3,27,100,59);using var small=new Font(RinkTypography.FamilyName,12,GraphicsUnit.Pixel);g.DrawString(rooms[i],small,white,x+4,48);}
                    Label("Разрешённые помещения",126,103,green);break;
                case 4:
                    Person(95,18,blue);Person(350,18,green);g.DrawLine(pen,130,48,310,48);
                    g.FillEllipse(green,140+wave*145,35,28,28);Label("₽",147+wave*145,39,white);
                    Label("Оплата тренеру отдельно",124,106,green);break;
                case 5:
                    Person(105,20,blue);Person(195,20,green);
                    Label("+",145,38,white);Label("+250 ₽",265,37,green);
                    g.FillRectangle(green,265,68,Math.Max(2,100*wave),5);Label("За дополнительного участника",80,106,white);break;
                default:
                    Zone(20,12,245,86);Zone(285,12,155,86);
                    Person(95,22,blue);Person(235-wave*95,22,red);
                    g.DrawLine(pen,265,10,265,100);Person(350,25,green);
                    Label("Без посторонних",45,105,red);Label("Физнагрузки",312,105,green);break;
            }
        }
        protected override void Dispose(bool disposing){if(disposing){Stop();timer.Dispose();}base.Dispose(disposing);}
    }
}
