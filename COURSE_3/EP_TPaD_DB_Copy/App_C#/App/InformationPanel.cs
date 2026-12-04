namespace LP_PopovD_App
{
    internal sealed class InformationPanel : TableLayoutPanel
    {
        internal static readonly RectangleF SceneBounds = new(120, 194, 1360, 420);
        internal static readonly RectangleF MapBounds = new(345, 627, 438, 60);
        internal static readonly RectangleF SiteBounds = new(817, 627, 438, 60);
        internal const string MapUrl = "https://yandex.ru/profile/143450221364";
        internal const string SiteUrl = "https://territoryhockeyufa.wixsite.com/site/nashi-kontakty";
        private readonly Panel viewport=new(){Dock=DockStyle.Fill,AutoScroll=true};
        private readonly TableLayoutPanel content=new(){Dock=DockStyle.Top,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=1,RowCount=0};
        private readonly List<Label> headings=new(), bodies=new();
        private readonly List<PictureBox> photos=new();
        private Font? titleFont,headingFont,bodyFont;
        private float currentScale;
        private bool resizing;
        private readonly Label title;
        internal InformationPanel()
        {
            DoubleBuffered=true;TabStop=false;AccessibleRole=AccessibleRole.Grouping;
            AccessibleName="Информация о тренировочном центре «Территория хоккея»";
            BackColor=viewport.BackColor=content.BackColor=IceDetailsPage.Background;
            ForeColor=IceDetailsPage.Ink;
            ColumnCount=1;RowCount=1;ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            RowStyles.Add(new RowStyle(SizeType.Percent,100));
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            viewport.Controls.Add(content);Controls.Add(viewport,0,0);
            title=AddLabel("ТЕРРИТОРИЯ ХОККЕЯ",true);
            AddLabel("О тренировочном центре",true);
            AddLabel("Тренировочный центр в Уфе для индивидуальной отработки хоккейных навыков. Две тренировочные зоны: 4 × 6 м и 4 × 10 м. Продолжительность сеанса — 60 минут.");
            AddLabel("Владение клюшкой",true);
            AddLabel("Дриблинг и контроль шайбы: маленькие и взрослые шайбы, в том числе тяжёлые и лёгкие; стальные и деревянные шарики; конусы для упражнений на координацию и точность движений.");
            AddLabel("Бросковая подготовка",true);
            AddLabel("Броски в пустые ворота и в ворота с имитатором вратаря. Отработка точности и контроля броска.");
            AddLabel("Физическая подготовка",true);
            AddLabel("Шведская стенка и отдельное место для физических упражнений.");
            AddLabel("Тренировки с тренерами",true);
            AddLabel("Доступны занятия с тренером. Стоимость и условия его услуг согласовываются отдельно. Дополнительный участник в арендованной зоне — 250 ₽ за сеанс.");
            AddLabel("Адрес и запись",true);
            AddLabel("Уфа, ул. Авроры, 17/2\nЕжедневно с 09:00 до 23:00, по записи\n+7 (917) 364-89-99\nterritorihockey@mail.ru");
            AddLabel("АВТОР ПРИЛОЖЕНИЯ",true);
            AddLabel("Серебряный призер первенства ПФО");
            AddLabel("Серебряный и бронзовый призер турнира Alga Cup Казань");
            AddLabel("Тренер");
            AddLabel("Самый лучший игрок в мире.");
            AddLabel("Фотографии автора",true);
            var gallery=new TableLayoutPanel{Dock=DockStyle.Top,AutoSize=true,ColumnCount=2,RowCount=2,Margin=new Padding(0,4,0,12)};
            gallery.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));gallery.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            gallery.RowStyles.Add(new RowStyle(SizeType.AutoSize));gallery.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            string[] names={"Author01.jpg","Author02.jpg","Author03.jpg","Author04.jpg"};
            for(int i=0;i<names.Length;i++)
            {
                var photo=new PictureBox{Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom,Height=240,BackColor=IceDetailsPage.Surface,Margin=new Padding(4),AccessibleName="Фотография автора "+(i+1)};
                using var stream=typeof(InformationPanel).Assembly.GetManifestResourceStream("LP_PopovD_App.Assets."+names[i]);
                if(stream!=null)
                {
                    using var original=Image.FromStream(stream);
                    photo.Image=new Bitmap(original);
                }
                else
                {
                    string path=Path.Combine(AppContext.BaseDirectory,"Assets",names[i]);
                    if(File.Exists(path)){using var original=Image.FromFile(path);photo.Image=new Bitmap(original);}
                }
                photos.Add(photo);gallery.Controls.Add(photo,i%2,i/2);
            }
            Append(gallery);
            if(photos.Any(p=>p.Image==null))AddLabel("Фотографии появятся после добавления файлов Author01–Author04.jpg в Assets.");
            viewport.SizeChanged+=(_,_)=>ResizeContent();
        }
        private void Append(Control control)
        {
            int row=content.RowCount++;content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            content.Controls.Add(control,0,row);
        }
        private Label AddLabel(string text,bool heading=false)
        {
            var label=new Label{Text=text,AutoSize=true,Dock=DockStyle.Top,UseMnemonic=false,
                TextAlign=heading?ContentAlignment.MiddleCenter:ContentAlignment.MiddleLeft,
                ForeColor=heading?IceDetailsPage.Muted:IceDetailsPage.Ink,Margin=new Padding(4,heading?14:3,4,heading?5:12)};
            (heading?headings:bodies).Add(label);Append(label);return label;
        }
        private void ResizeContent()
        {
            if(resizing)return;
            resizing=true;
            try
            {
                int side=Math.Max(12,(viewport.ClientSize.Width-Math.Min(1060,viewport.ClientSize.Width))/2);
                viewport.Padding=new Padding(side,8,side,8);
                int width=Math.Max(80,viewport.ClientSize.Width-viewport.Padding.Horizontal-SystemInformation.VerticalScrollBarWidth-8);
                content.MaximumSize=new Size(width,0);
                foreach(var label in headings.Concat(bodies))label.MaximumSize=new Size(Math.Max(60,width-8),0);
                foreach(var photo in photos)photo.Height=Math.Max(100,Math.Min(350,width/2-12));
            }
            finally{resizing=false;}
        }
        internal void SetSceneBounds(Rectangle bounds)
        {
            float scale=Math.Max(.65f,bounds.Width/SceneBounds.Width);
            Bounds=bounds;
            if(Math.Abs(scale-currentScale)>.001f)
            {
                currentScale=scale;
                var oldTitle=titleFont;var oldHeading=headingFont;var oldBody=bodyFont;
                titleFont=new Font(RinkTypography.FamilyName,Math.Max(25,34*scale),FontStyle.Bold,GraphicsUnit.Pixel);
                headingFont=new Font(RinkTypography.FamilyName,Math.Max(19,25*scale),FontStyle.Bold,GraphicsUnit.Pixel);
                bodyFont=new Font(RinkTypography.FamilyName,Math.Max(16,21*scale),GraphicsUnit.Pixel);
                foreach(var heading in headings)heading.Font=heading==title?titleFont:headingFont;
                foreach(var body in bodies)body.Font=bodyFont;
                oldTitle?.Dispose();oldHeading?.Dispose();oldBody?.Dispose();
            }
            ResizeContent();
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing)
                foreach(var photo in photos){photo.Image?.Dispose();photo.Image=null;}
            base.Dispose(disposing);
            if(disposing){titleFont?.Dispose();headingFont?.Dispose();bodyFont?.Dispose();}
        }
    }
}
