using System.Drawing.Drawing2D;

namespace LP_PopovD_App
{
    // Each animation demonstrates the rule, rather than relying on generic footage.
    internal static class RentalRuleDiagram
    {
        private record Step(string Caption,string Detail,bool Allowed);
        private static readonly Step[][] Scenes =
        {
            new Step[]{new("Конусы","Свободное использование",true),new("Шайбы и шарики","Дриблинг и броски",true)},
            new Step[]{new("Удар по шайбе","Обычная тренировка",true),new("Случайный удар","Естественный износ",true),new("Намеренная поломка","Запрещено",false)},
            new Step[]{new("Своя зона","Тренироваться можно",true),new("Чужая зона","Вход запрещён",false)},
            new Step[]{new("Раздевалка / туалет","Свободный доступ",true),new("Буфет / зал ожидания","Свободный доступ",true)},
            new Step[]{new("Арендатор → центр","Оплата аренды",true),new("Арендатор → тренер","Отдельная оплата",true)},
            new Step[]{new("Арендатор","Стоимость аренды",true),new("+ 1 участник","Доплата 250 ₽",true),new("+ 2 участника","Доплата 500 ₽",true)},
            new Step[]{new("Участник","Тренировочная зона",true),new("Сопровождающий","Зал ожидания",true),new("Посторонний","Тренерская / тренировка / ОФП",false)},
            new Step[]{new("24 часа и более","Удержание 0%",true),new("Менее 24 часов","Расчётное удержание 20%",true)}
        };
        internal static void Draw(Graphics g,Rectangle bounds,int kind,double seconds,Font font)
        {
            if(bounds.Width<30||bounds.Height<40)return;
            var steps=Scenes[Math.Clamp(kind,0,Scenes.Length-1)];
            int gap=6,w=Math.Max(1,(bounds.Width-gap*(steps.Length-1))/steps.Length);
            if(w<12)return;
            int active=(int)(seconds/2)%steps.Length;
            var old=g.SmoothingMode;g.SmoothingMode=SmoothingMode.AntiAlias;
            for(int i=0;i<steps.Length;i++)
            {
                var step=steps[i];var r=new Rectangle(bounds.X+i*(w+gap),bounds.Y,w,bounds.Height);
                Color tone=step.Allowed?Color.FromArgb(99,213,167):Color.FromArgb(255,123,128);
                using var background=new SolidBrush(IceDetailsPage.Surface);
                using var outline=new Pen(i==active?tone:Color.FromArgb(70,102,128),i==active?2:1);
                g.FillRectangle(background,r);g.DrawRectangle(outline,r.X,r.Y,r.Width-1,r.Height-1);
                var title=new Rectangle(r.X+3,r.Y+4,Math.Max(1,r.Width-6),42);
                var detail=new Rectangle(r.X+3,r.Y+52,Math.Max(1,r.Width-6),Math.Max(1,r.Height-78));
                var flags=TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak;
                TextRenderer.DrawText(g,step.Caption,font,title,IceDetailsPage.Ink,flags);
                TextRenderer.DrawText(g,step.Detail,font,detail,tone,flags);
                float y=r.Bottom-13,x=r.Left+r.Width/2f;
                using var pen=new Pen(tone,2.4f){StartCap=LineCap.Round,EndCap=LineCap.Round};
                if(step.Allowed)
                {
                    g.DrawLines(pen,new[]{new PointF(x-7,y),new PointF(x-2,y+5),new PointF(x+8,y-6)});
                }
                else
                {
                    g.DrawLine(pen,x-6,y-6,x+6,y+6);g.DrawLine(pen,x+6,y-6,x-6,y+6);
                }
                if(i==active&&seconds>0)
                {
                    float progress=(float)(seconds/2-Math.Floor(seconds/2));
                    using var marker=new SolidBrush(tone);
                    g.FillRectangle(marker,r.Left+2,r.Bottom-3,Math.Max(1,(r.Width-4)*progress),2);
                }
            }
            g.SmoothingMode=old;
        }
    }
}
