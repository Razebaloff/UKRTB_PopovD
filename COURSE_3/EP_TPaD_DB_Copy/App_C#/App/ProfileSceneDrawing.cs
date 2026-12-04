using System.Drawing.Drawing2D;

namespace LP_PopovD_App
{
    // Same 1600x800 coordinate system, ice backdrop, club header and capsule geometry
    // as the other screens. Only the static material is cached, never personal data.
    internal static class ProfileSceneDrawing
    {
        internal static readonly string[] ProfileLabels={"Фамилия","Имя","Отчество","Номер телефона"};
        internal static readonly string[] AccountLabels={"Логин","Электронная почта","Номер телефона","Пароль"};
        internal static readonly RectangleF SaveBounds=new(575,610,450,54);
        internal static readonly RectangleF SelectorBounds=new(505,340,590,66);
        internal static readonly RectangleF SwitchBounds=new(555,425,490,54);
        internal static readonly RectangleF AddBounds=new(555,497,490,54);
        internal static readonly RectangleF PasswordChangeBounds=new(1060,517,245,55);
        internal static readonly RectangleF EmailVerificationBounds=new(1060,359,245,55);
        internal static readonly RectangleF PhoneVerificationBounds=new(1060,438,245,55);
        internal static readonly RectangleF AccountSaveBounds=new(395,610,390,54);
        internal static readonly RectangleF TerminateBounds=new(815,610,390,54);
        internal static readonly RectangleF MessageBounds=new(285,665,1030,27);
        internal static readonly RectangleF PanelBounds=new(260,188,1080,505);
        internal static RectangleF FieldBounds(int row,bool account=false)
        {
            // Four rows and the action share the same central panel as Profile.
            const float rowHeight=55,step=79;
            float top=280;
            return new(account?637.5f:590,top+row*step,account&&row>=1?410:575,rowHeight);
        }
        internal static RectangleF LabelBounds(int row,bool account=false)
        {
            RectangleF field=FieldBounds(row,account);
            return new(field.X-250,field.Y,240,field.Height);
        }
        internal static RectangleF BackBounds(AppScreen screen)=>screen is AppScreen.Profile or AppScreen.RegistrationProfile or AppScreen.Account
            ?new RectangleF(690,720,220,52):RinkDrawing.MenuBackBounds;
        internal static bool IsSection(AppScreen screen)=>screen is AppScreen.Profile or AppScreen.Account or AppScreen.SwitchAccount or AppScreen.RegistrationProfile;
        internal static string Heading(AppScreen screen)=>screen switch
        {AppScreen.Profile=>"ПРОФИЛЬ",AppScreen.RegistrationProfile=>"РЕГИСТРАЦИЯ — ПРОФИЛЬ",AppScreen.Account=>"АККАУНТ",_=>"СМЕНИТЬ АККАУНТ"};
        internal static void Draw(Graphics g,AppScreen screen,bool includeControls)
        {
            using var body=new LinearGradientBrush(PanelBounds,
                Color.FromArgb(248,19,45,65),Color.FromArgb(248,12,34,57),90);
            using var border=new Pen(Color.FromArgb(166,198,219,232),2);
            // A rounded capsule panel echoes the existing controls; a rectangular
            // inner panel gives the fields adequate width at the smallest window.
            using var card=new GraphicsPath();
            var r=PanelBounds;const float c=38;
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
            g.DrawString(UiLanguage.T(Heading(screen)),titleFont,white,new RectangleF(300,205,1000,60),center);
            if(screen==AppScreen.SwitchAccount)
            {
                g.DrawString(UiLanguage.T("Выберите аккаунт, в который уже выполнен вход на этом устройстве."),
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
                string[] labels=screen==AppScreen.Account?AccountLabels:ProfileLabels;
                for(int i=0;i<labels.Length;i++)
                {
                    bool account=screen==AppScreen.Account;
                    RectangleF b=FieldBounds(i,account);
                    g.DrawString(UiLanguage.T(labels[i]),labelFont,pale,LabelBounds(i,account),left);
                    if(includeControls||screen==AppScreen.RegistrationProfile)Field(g,b);
                }
                if(includeControls)
                {
                    if(screen==AppScreen.Account)
                    {
                        JerseyDrawing.DrawCapsule(g,EmailVerificationBounds,"ПОДТВЕРДИТЬ",false);
                        JerseyDrawing.DrawCapsule(g,PhoneVerificationBounds,"ПОДТВЕРДИТЬ",false);
                        JerseyDrawing.DrawCapsule(g,PasswordChangeBounds,"СМЕНИТЬ",true);
                        JerseyDrawing.DrawCapsule(g,AccountSaveBounds,"РЕДАКТИРОВАТЬ",true);
                        JerseyDrawing.DrawCapsule(g,TerminateBounds,"ВЫЙТИ ИЗ АККАУНТА",false);
                    }
                    else JerseyDrawing.DrawCapsule(g,SaveBounds,screen==AppScreen.RegistrationProfile?"ПРОДОЛЖИТЬ":"РЕДАКТИРОВАТЬ",true);
                }
            }
            if(includeControls)JerseyDrawing.DrawCapsule(g,BackBounds(screen),"НАЗАД",false);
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
