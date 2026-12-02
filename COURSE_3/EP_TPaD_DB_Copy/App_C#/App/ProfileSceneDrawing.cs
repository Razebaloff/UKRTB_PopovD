using System.Drawing.Drawing2D;

namespace LP_PopovD_App
{
    // Same 1600x800 coordinate system, ice backdrop, club header and capsule geometry
    // as the other screens. Only the static material is cached, never personal data.
    internal static class ProfileSceneDrawing
    {
        internal static readonly string[] ProfileLabels={"Фамилия","Имя","Отчество","Номер телефона"};
        internal static readonly string[] AccountLabels={"Логин","Электронная почта","Номер телефона"};
        internal static readonly RectangleF SaveBounds=new(575,610,450,54);
        internal static readonly RectangleF SelectorBounds=new(505,340,590,66);
        internal static readonly RectangleF SwitchBounds=new(555,458,490,58);
        internal static readonly RectangleF AddBounds=new(555,535,490,58);
        internal static readonly RectangleF MessageBounds=new(235,669,1130,31);
        internal static RectangleF FieldBounds(int row)=>new(590,280+row*79,575,55);
        internal static bool IsSection(AppScreen screen)=>screen is AppScreen.Profile or AppScreen.Account or AppScreen.SwitchAccount;
        internal static string Heading(AppScreen screen)=>screen switch
        {AppScreen.Profile=>"ПРОФИЛЬ",AppScreen.Account=>"АККАУНТ",_=>"СМЕНИТЬ АККАУНТ"};
        internal static void Draw(Graphics g,AppScreen screen,bool includeControls)
        {
            using var panel=JerseyDrawing.Capsule(new RectangleF(260,188,1080,505));
            using var body=new LinearGradientBrush(new RectangleF(260,188,1080,505),
                Color.FromArgb(248,19,45,65),Color.FromArgb(248,12,34,57),90);
            using var border=new Pen(Color.FromArgb(166,198,219,232),2);
            // A rounded capsule panel echoes the existing controls; a rectangular
            // inner panel gives the fields adequate width at the smallest window.
            using var card=new GraphicsPath();
            var r=new RectangleF(260,188,1080,505);const float c=38;
            card.AddArc(r.Left,r.Top,c,c,180,90);card.AddArc(r.Right-c,r.Top,c,c,270,90);
            card.AddArc(r.Right-c,r.Bottom-c,c,c,0,90);card.AddArc(r.Left,r.Bottom-c,c,c,90,90);card.CloseFigure();
            g.FillPath(body,card);g.DrawPath(border,card);
            using var titleFont=new Font(RinkTypography.FamilyName,35,FontStyle.Bold,GraphicsUnit.Pixel);
            using var labelFont=new Font(RinkTypography.FamilyName,22,FontStyle.Bold,GraphicsUnit.Pixel);
            using var smallFont=new Font(RinkTypography.FamilyName,20,FontStyle.Regular,GraphicsUnit.Pixel);
            using var white=new SolidBrush(Color.FromArgb(239,249,255));
            using var pale=new SolidBrush(Color.FromArgb(176,214,235));
            using var center=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center};
            using var left=new StringFormat{Alignment=StringAlignment.Near,LineAlignment=StringAlignment.Center};
            g.DrawString(Heading(screen),titleFont,white,new RectangleF(300,205,1000,60),center);
            if(screen==AppScreen.SwitchAccount)
            {
                g.DrawString("Выберите аккаунт, в который уже выполнен вход на этом устройстве.",
                    smallFont,pale,new RectangleF(300,270,1000,55),center);
                if(includeControls)
                {
                    Field(g,SelectorBounds);
                    JerseyDrawing.DrawCapsule(g,SwitchBounds,"ПЕРЕКЛЮЧИТЬСЯ",true);
                    JerseyDrawing.DrawCapsule(g,AddBounds,"ВОЙТИ В ДРУГОЙ АККАУНТ",false);
                }
            }
            else
            {
                string[] labels=screen==AppScreen.Profile?ProfileLabels:AccountLabels;
                for(int i=0;i<labels.Length;i++)
                {
                    RectangleF b=FieldBounds(i);
                    g.DrawString(labels[i],labelFont,pale,new RectangleF(340,b.Y,240,b.Height),left);
                    Field(g,b);
                }
                if(screen==AppScreen.Profile&&includeControls)
                    JerseyDrawing.DrawCapsule(g,SaveBounds,"СОХРАНИТЬ",true);
            }
            if(includeControls)JerseyDrawing.DrawCapsule(g,RinkDrawing.MenuBackBounds,"НАЗАД",false);
        }
        private static void Field(Graphics g,RectangleF bounds)
        {
            using var path=JerseyDrawing.Capsule(bounds);
            using var fill=new SolidBrush(JerseyFieldDrawing.FallbackFill);
            using var edge=new Pen(Color.FromArgb(100,145,188,214),1.5f);
            g.FillPath(fill,path);g.DrawPath(edge,path);
        }
    }
}
