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
                var title=new Rectangle(r.X+3,r.Y+4,Math.Max(1,r.Width-6),33);
                var detail=new Rectangle(r.X+3,r.Y+91,Math.Max(1,r.Width-6),Math.Max(1,r.Height-115));
                var flags=TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak;
                TextRenderer.DrawText(g,step.Caption,font,title,IceDetailsPage.Ink,flags);
                TextRenderer.DrawText(g,step.Detail,font,detail,tone,flags);
                DrawAction(g,new RectangleF(r.X+6,r.Y+37,Math.Max(1,r.Width-12),52),kind,i,
                    i==active?(float)(seconds/2-Math.Floor(seconds/2)):0.4f,tone);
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
        // Vector illustrations supplement the offline video with visible,
        // rule-specific actions; no image allocations or layout per frame.
        private static void DrawAction(Graphics g,RectangleF area,int kind,int step,float t,Color tone)
        {
            if(area.Width<15)return;
            var state=g.Save();
            g.SetClip(area);
            float scale=Math.Min(area.Width/116f,area.Height/52f);
            g.TranslateTransform(area.X+(area.Width-116*scale)/2,area.Y+(area.Height-52*scale)/2);
            g.ScaleTransform(scale,scale);
            using var ink=new Pen(Color.FromArgb(230,245,255),2){StartCap=LineCap.Round,EndCap=LineCap.Round};
            using var accent=new Pen(tone,2.5f){StartCap=LineCap.Round,EndCap=LineCap.Round};
            using var bright=new SolidBrush(tone);
            using var white=new SolidBrush(Color.FromArgb(230,245,255));
            using var dark=new SolidBrush(Color.FromArgb(9,24,39));
            using var ice=new SolidBrush(Color.FromArgb(47,91,121));
            void Person(float x,float y)
            {
                g.DrawEllipse(ink,x-4,y,8,8);
                g.DrawLine(ink,x,y+9,x,y+23);
                g.DrawLine(ink,x-8,y+13,x+8,y+13);
                g.DrawLine(ink,x,y+23,x-6,y+32);
                g.DrawLine(ink,x,y+23,x+6,y+32);
            }
            void Arrow(float x1,float y1,float x2,float y2)
            {
                using var arrow=new Pen(tone,2){EndCap=LineCap.ArrowAnchor};
                g.DrawLine(arrow,x1,y1,x2,y2);
            }
            void Coin(float x,float y)
            {
                g.FillEllipse(bright,x-6,y-6,12,12);
                g.DrawEllipse(ink,x-6,y-6,12,12);
                g.DrawLine(ink,x-2,y-2,x+2,y-2);
                g.DrawLine(ink,x,y-4,x,y+3);
            }
            void Cone(float x,float y)
            {
                g.FillPolygon(bright,new[]{new PointF(x,y-15),new PointF(x-8,y),new PointF(x+8,y)});
                g.DrawLine(ink,x-10,y,x+10,y);
            }
            void Barrier(float x,float y)
            {
                g.DrawLine(accent,x-6,y-6,x+6,y+6);g.DrawLine(accent,x+6,y-6,x-6,y+6);
            }
            void Door(float x)
            {
                g.DrawRectangle(ink,x,4,27,42);g.FillEllipse(white,x+21,24,3,3);
            }
            switch(kind)
            {
                case 0:
                    if(step==0){Cone(18,42);Cone(55,42);Cone(94,42);}
                    g.DrawLine(ink,10,7,30,34);g.DrawLine(ink,30,34,40,34);
                    g.FillEllipse(dark,39+65*t,35,10,6);g.DrawEllipse(ink,39+65*t,35,10,6);
                    if(step==1)Arrow(49,25,102,25);
                    break;
                case 1:
                    if(step==0)
                    {
                        g.DrawLine(ink,10,5,35,35);g.DrawLine(ink,35,35,46,35);
                        g.FillEllipse(white,47+45*t,38,10,5);Arrow(55,26,101,26);
                    }
                    else
                    {
                        Cone(79,42);g.DrawLine(ink,10+32*t,5,32+32*t,32);
                        g.DrawLine(ink,32+32*t,32,49+32*t,32);
                        if(step==2){g.DrawLines(accent,new[]{new PointF(80,29),new PointF(75,35),new PointF(81,39),new PointF(76,44)});Barrier(98,12);}
                    }
                    break;
                case 2:
                    g.FillRectangle(ice,5,5,106,42);g.DrawRectangle(ink,5,5,106,42);
                    g.DrawLine(ink,58,5,58,47);g.DrawEllipse(ink,22,17,18,18);g.DrawEllipse(ink,76,17,18,18);
                    if(step==0){g.FillEllipse(bright,13+30*t,24,8,8);Arrow(15,13,48,13);}
                    else {g.FillEllipse(white,13+Math.Min(33,45*t),24,8,8);Barrier(58,26);g.DrawLine(accent,58,6,58,46);}
                    break;
                case 3:
                    Door(6);Door(82);Person(37+39*t,10);Arrow(33,45,82,45);
                    break;
                case 4:
                    Person(15,7);
                    if(step==0){g.DrawRectangle(ink,80,13,30,27);g.DrawLines(ink,new[]{new Point(76,13),new Point(95,4),new Point(114,13)});}
                    else {Person(98,7);g.DrawLine(ink,108,9,108,41);}
                    Arrow(28,27,79,27);Coin(35+37*t,18);
                    break;
                case 5:
                    for(int i=0;i<=step;i++)Person(19+39*i,8);
                    if(step>0)Coin(19+39*step,8+32*t);
                    break;
                case 6:
                    Door(79);Person(13+Math.Min(45,54*t),9);
                    Arrow(25,46,72,46);if(step==2)Barrier(74,25);
                    else g.FillEllipse(bright,86,17,11,11);
                    break;
                case 7:
                    g.DrawEllipse(ink,8,5,42,42);
                    g.DrawLine(ink,29,26,29,12);
                    float angle=(float)(t*Math.PI*2);
                    g.DrawLine(accent,29,26,29+13*(float)Math.Sin(angle),26-13*(float)Math.Cos(angle));
                    Arrow(54,26,82,26);Coin(94,26);
                    if(step==0)g.DrawLine(accent,87,19,101,33);
                    break;
            }
            g.Restore(state);
        }
    }
}
