namespace LP_PopovD_App
{
    internal sealed class InformationPanel : UserControl
    {
        internal const string MapUrl="https://yandex.ru/profile/143450221364";
        internal const string SiteUrl="https://territoryhockeyufa.wixsite.com/site/nashi-kontakty";
        internal const string AboutUrl="https://territoryhockeyufa.wixsite.com/site/o-nas";
        internal const string PlayerUrl="https://samara.fhr.ru/players/popov-daniil-dmitrievich-2008-02-01-1768471/";
        internal const string TeamUrl="https://samara.fhr.ru/tournaments/pervenstvo-ppfo-5153197/salavat-yulaev_1775038/";
        internal const string TeamArchiveUrl="https://ufo.fhr.ru/tournaments/pervenstvo-ufo-1764307/salavat-yulaev_1775038/";
        private readonly IceDetailsPage main;
        private IceDetailsPage? author;
        private readonly Action<string> openLink;
        internal InformationPanel(Action? back=null,Action<string>? link=null)
        {
            AutoScaleMode=AutoScaleMode.None;Dock=DockStyle.Fill;DoubleBuffered=true;
            BackColor=IceDetailsPage.Background;AccessibleName="Информация о тренировочном центре";
            openLink=link??(_=>{});
            main=new IceDetailsPage("ТЕРРИТОРИЯ ХОККЕЯ",1040);
            main.AddInlineAction("ОБ АВТОРЕ ПРИЛОЖЕНИЯ  ›",OpenAuthor);
            main.AddSection("О ТРЕНИРОВОЧНОМ ЦЕНТРЕ");
            main.AddField("Назначение","Хоккейный тренировочный центр в Уфе. Самостоятельные занятия и тренировки со специалистом; индивидуальный подход к детям.");
            main.AddSection("НАПРАВЛЕНИЯ ПОДГОТОВКИ");
            main.AddField("Владение клюшкой","Дриблинг, контроль шайбы и координация. В каталоге приложения предусмотрены шайбы различной массы, деревянные и стальные шарики, конусы.");
            main.AddField("Бросковая подготовка","Работа над хоккейным броском. В приложении описаны упражнения в пустые ворота и в ворота с имитатором вратаря.");
            main.AddField("Хоккейная ОФП","Общая физическая подготовка и упражнения для хоккеистов.");
            main.AddField("Тренировки со специалистом","На сайте центра указаны индивидуальная работа с детьми, занятия с тренером и мастер-классы.");
            main.AddSection("ДОПОЛНИТЕЛЬНЫЕ УСЛУГИ");
            main.AddField("Свободное посещение","На сайте центра опубликованы сведения о свободном катании по записи, с 09:00 до 15:00. Наличие сеансов необходимо уточнять.");
            main.AddField("Дни рождения","По информации центра доступны игровая и бросковая зоны, кафе, конкурсы и подарок. Условия уточняются при записи.");
            main.AddSection("АРЕНДА В ПРИЛОЖЕНИИ");
            main.AddField("Тренировочные зоны","Зона 1 — 4 × 6 м (24 м²). Зона 2 — 4 × 10 м (40 м²). Сеанс — 60 минут. Размеры и порядок бронирования приведены по данным проекта.");
            main.AddField("Стоимость и запись","Актуальная стоимость аренды отображается в деталях выбранного сеанса. Тренировки с тренером и дополнительные услуги согласовываются отдельно. Цены старого сайта не используются для расчёта заказа.");
            main.AddSection("КОНТАКТЫ И РЕЖИМ РАБОТЫ");
            main.AddField("Адрес","Уфа, ул. Авроры, 17 (во дворе); адрес в справочнике — 17/2.");
            main.AddField("Режим работы","Ежедневно, 09:00–23:00, по предварительной записи (по сайту центра).");
            main.AddField("Телефон","+7 (917) 364-89-99");
            main.AddField("Электронная почта","territorihockey@mail.ru");
            main.AddSection("ИСТОЧНИКИ");
            main.AddInlineAction("ОФИЦИАЛЬНЫЙ САЙТ · О ЦЕНТРЕ",()=>openLink(AboutUrl));
            main.AddInlineAction("КОНТАКТЫ ЦЕНТРА",()=>openLink(SiteUrl));
            main.AddInlineAction("ОТКРЫТЬ В ЯНДЕКС КАРТАХ",()=>openLink(MapUrl));
            main.AddAction("НАЗАД В ГЛАВНОЕ МЕНЮ",false,back??(()=>{}));
            Controls.Add(main);
        }
        internal void OpenAuthor()
        {
            if(author!=null)return;
            var details=new IceDetailsPage("ОБ АВТОРЕ",1040);
            details.AddSection("ПОПОВ ДАНИИЛ ДМИТРИЕВИЧ");
            details.AddField("Хоккейная школа","«Салават Юлаев», Уфа. Команда 2008 года рождения. В карточке ФХР указано зачисление в школу 1 сентября 2015 года.");
            details.AddField("Игровой профиль","Защитник · левый хват · игровой номер 5. Дата рождения: 01.02.2008.");
            details.AddField("Соревнования","В архивных заявках ФХР указан в составе «Салавата Юлаева» на первенства УФО и ППФО. Индивидуальные показатели матчей и очков в доступной карточке не опубликованы.");
            details.AddSection("ДОСТИЖЕНИЯ И ДЕЯТЕЛЬНОСТЬ");
            details.AddField("По сведениям автора","Серебряный призер первенства ПФО.\nСеребряный и бронзовый призер турнира Alga Cup Казань.\nТренер.");
            details.AddField("Девиз автора","Самый лучший игрок в мире.");
            details.AddSection("ФОТОГРАФИИ");
            var gallery=new TableLayoutPanel{Height=560,ColumnCount=2,RowCount=2,BackColor=IceDetailsPage.Background};
            for(int i=0;i<2;i++){gallery.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));gallery.RowStyles.Add(new RowStyle(SizeType.Percent,50));}
            for(int i=1;i<=4;i++)
            {
                var photo=new PictureBox{Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom,BackColor=IceDetailsPage.Surface,Margin=new Padding(5),AccessibleName="Фотография автора "+i};
                using var stream=typeof(InformationPanel).Assembly.GetManifestResourceStream($"LP_PopovD_App.Assets.Author{i:00}.jpg");
                if(stream!=null){using var image=Image.FromStream(stream);photo.Image=new Bitmap(image);}
                photo.Disposed+=(_,_)=>photo.Image?.Dispose();
                gallery.Controls.Add(photo,(i-1)%2,(i-1)/2);
            }
            details.AddIllustration(gallery);
            details.AddSection("КОМАНДНЫЕ ФОТОГРАФИИ · САЛАВАТ ЮЛАЕВ 2008");
            details.AddField("Первенство ППФО","Командная фотография из официальной карточки ФХР.");
            details.AddIllustration(new TeamPhotoCard(TeamPhotoCard.PpfoPhoto, "Командная фотография ППФО",()=>openLink(TeamUrl)));
            details.AddField("Первенство УФО","Командная фотография из архивной карточки ФХР.");
            details.AddIllustration(new TeamPhotoCard(TeamPhotoCard.UfoPhoto, "Командная фотография УФО",()=>openLink(TeamArchiveUrl)));
            details.AddSection("ОФИЦИАЛЬНЫЕ ИСТОЧНИКИ");
            details.AddInlineAction("ФХР · КАРТОЧКА ИГРОКА",()=>openLink(PlayerUrl));
            details.AddInlineAction("ФХР · СОСТАВ КОМАНДЫ ППФО",()=>openLink(TeamUrl));
            details.AddInlineAction("ФХР · СОСТАВ КОМАНДЫ УФО",()=>openLink(TeamArchiveUrl));
            details.AddAction("НАЗАД К ИНФОРМАЦИИ",false,CloseAuthor);
            author=details;details.Visible=false;Controls.Add(details);details.BringToFront();main.Visible=false;details.Visible=true;
            details.SelectNextControl(null,true,true,true,true);
        }
        internal void CloseAuthor()
        {
            if(author==null)return;
            var old=author;author=null;main.Visible=true;main.BringToFront();Controls.Remove(old);old.Dispose();
            main.SelectNextControl(null,true,true,true,true);
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys keyData)
        {
            if(author!=null&&keyData==Keys.Escape){CloseAuthor();return true;}
            return base.ProcessCmdKey(ref msg,keyData);
        }
    }
}
