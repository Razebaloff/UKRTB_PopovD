using System.Globalization;
using System.Reflection;
using System.Runtime.ExceptionServices;
using LP_PopovD_App;

internal static class WinFormsChecks
{
    [STAThread]
    private static int Main(string[] commandLine)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if(commandLine.Contains("--media-only",StringComparer.Ordinal))
        {
            Console.WriteLine($"Passed: {OfflineMediaChecks()} offline media checks.");
            return 0;
        }
        if(commandLine.Contains("--profile-only",StringComparer.Ordinal))
        {
            int count=0;
            void Run(string name,Func<int> check){Console.WriteLine("START "+name);count+=check();Console.WriteLine("PASS "+name);}
            Run(nameof(ProfileEditState),ProfileEditState);
            Run(nameof(AccountSelectorVisuals),AccountSelectorVisuals);
            Run(nameof(AccountSelectorPopupLifetime),AccountSelectorPopupLifetime);
            Run(nameof(EmbeddedSectionChecks),EmbeddedSectionChecks);
            Run(nameof(RentalDetailsChecks),RentalDetailsChecks);
            Run(nameof(LanguageChecks),LanguageChecks);
            Run(nameof(MenuPhysicsChecks),MenuPhysicsChecks);
            Run(nameof(DetailsViewportChecks),DetailsViewportChecks);
            Run(nameof(CancellationAndSortingChecks),CancellationAndSortingChecks);
            Run(nameof(OrderLifecycleChecks),OrderLifecycleChecks);
            Run(nameof(OfflineMediaChecks),OfflineMediaChecks);
            Console.WriteLine($"Passed: {count} profile and account UI checks.");
            return 0;
        }
        int checks = 0, drawingExceptions = 0;
        void Observe(object? sender, FirstChanceExceptionEventArgs e)
        {
            if (e.Exception is ArgumentException or ObjectDisposedException) drawingExceptions++;
        }
        AppDomain.CurrentDomain.FirstChanceException += Observe;
        try
        {
            using Form host = new() { AutoScaleMode = AutoScaleMode.None, ClientSize = new Size(800, 180), ShowInTaskbar = false };
            float[] scales = { 1.068f, 1.068f, 1.068f, .8f, .8f, 1, 1, 1.25f, 1.25f, 1.5f, 2, 2, 1.068f };
            foreach (string kind in new[] { "RememberCheckBox", "CapsuleButton", "CapsuleInput" })
            {
                Type type = typeof(Form1).Assembly.GetType("LP_PopovD_App." + kind, throwOnError: true)!;
                object? instance = kind == "CapsuleInput"
                    ? Activator.CreateInstance(type, BindingFlags.Instance | BindingFlags.NonPublic, null,
                        new object[] { "Логин", "ВВЕДИТЕ ЛОГИН", false, 64 }, CultureInfo.InvariantCulture)
                    : kind == "CapsuleButton"
                        ? Activator.CreateInstance(type, BindingFlags.Instance | BindingFlags.NonPublic, null,
                            new object[] { false }, CultureInfo.InvariantCulture)
                        : Activator.CreateInstance(type, nonPublic: true);
                using Control control = (Control)instance!;
                control.Bounds = kind == "RememberCheckBox" ? new Rectangle(0, 0, 359, 30) : new Rectangle(0, 0, 480, 64);
                if (kind == "CapsuleButton" && (control.Region == null ||
                    control.Region.IsVisible(0, 0) || !control.Region.IsVisible(240, 32)))
                    throw new InvalidOperationException("Овальная кнопка содержит прямоугольные углы.");
                control.Text = kind == "CapsuleButton" ? "ВОЙТИ" : control.Text;
                host.Controls.Add(control);
                host.CreateControl();
                control.CreateControl();
                MethodInfo setScale = type.GetMethod("SetScale", BindingFlags.Instance | BindingFlags.NonPublic)!;
                MethodInfo paint = type.GetMethod("OnPaint", BindingFlags.Instance | BindingFlags.NonPublic)!;
                for (int round = 0; round < 5; round++)
                    foreach (float scale in scales)
                    {
                        setScale.Invoke(control, new object[] { scale });
                        Font first = control.Font;
                        setScale.Invoke(control, new object[] { scale });
                        if (!ReferenceEquals(first, control.Font))
                            throw new InvalidOperationException(kind + ": повторный масштаб заменил шрифт.");
                        using Bitmap image = new(control.Width, control.Height);
                        control.DrawToBitmap(image, control.ClientRectangle);
                        using Graphics g = Graphics.FromImage(image);
                        // Прямой вызов гарантирует проверку OnPaint даже у скрытого окна теста.
                        using PaintEventArgs args = new(g, control.ClientRectangle);
                        paint.Invoke(control, new object[] { args });
                        foreach (Control text in Descendants(control))
                            g.MeasureString("ПРОВЕРКА", text.Font);
                        if (control is CheckBox check)
                        {
                            check.Checked = !check.Checked;
                            paint.Invoke(control, new object[] { args });
                        }
                        checks++;
                    }
                host.Controls.Remove(control);
            }
            checks += ButtonDpiChecks.Run();
            checks += VerificationRevealChecks.Run();
            checks += VisualFeedbackChecks.Run();
            checks += RentalDetailsChecks();
            checks += ProfileDialogs();
            checks += ProfileEditState();
            checks += DeviceSessionPersistence();
            checks += ShapedTransitionSnapshot();
            checks += ScheduleNavigation();
            string reportPath=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".pdf");
            try
            {
                var reportRows=Enumerable.Range(0,70).Select(i=>new HockeyOrder(Guid.NewGuid(),new DateTime(2027,1,1),i%11,3,new string('Я',80),"Новый",1234.50m,"test",1)).ToArray();
                OrderPdf.Write(reportPath,reportRows,"Мои заказы","test","Пользователь");
                using var pdf=PdfSharp.Pdf.IO.PdfReader.Open(reportPath,PdfSharp.Pdf.IO.PdfDocumentOpenMode.Import);
                if(pdf.PageCount<2)throw new InvalidOperationException("PDF: нет разбиения на страницы.");
                checks++;
            }
            finally{if(File.Exists(reportPath))File.Delete(reportPath);}
            if (drawingExceptions != 0)
                throw new InvalidOperationException("Исключения отрисовки: " + drawingExceptions);
            Console.WriteLine($"Passed: {checks} native WinForms paint cycles; drawing exceptions: 0.");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error.ToString());
            return 1;
        }
        finally { AppDomain.CurrentDomain.FirstChanceException -= Observe; }
    }

    private static int ProfileDialogs()
    {
        Assembly app=typeof(Form1).Assembly;
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        object Make(string name,params object?[] args)=>Activator.CreateInstance(app.GetType("LP_PopovD_App."+name,true)!,flags,null,args,CultureInfo.InvariantCulture)!;
        using var profile=(Control)Make("ProfileMenuButton");
        Type profileType=profile.GetType();
        var buttons=profile.Controls.OfType<Button>().ToArray();
        if(buttons.Length!=3||!buttons.Select(b=>b.Text).SequenceEqual(new[]{"Профиль","Аккаунт","Сменить аккаунт"}))
            throw new InvalidOperationException("Missing inline profile action.");
        var expand=profileType.GetMethod("SetExpanded",flags)!;
        var expanded=profileType.GetProperty("Expanded",flags)!;
        var mainCaption=profileType.GetProperty("ShowMainCaption",flags)!;
        var activate=profileType.GetMethod("Activate",flags)!;
        foreach(int diameter in new[]{124,207,350,465})
        {
            profile.Size=new Size(diameter,diameter);
            expand.Invoke(profile,new object[]{true});
            if(!(bool)expanded.GetValue(profile)!||(bool)mainCaption.GetValue(profile)!||buttons.Any(b=>!b.Visible))
                throw new InvalidOperationException("Original caption must disappear and all three actions must become visible.");
            foreach(var button in buttons)
            {
                Rectangle b=button.Bounds;
                double r=diameter/2d;
                foreach(Point corner in new[]{new Point(b.Left,b.Top),new Point(b.Right,b.Top),new Point(b.Left,b.Bottom),new Point(b.Right,b.Bottom)})
                    if(Math.Pow(corner.X-r,2)+Math.Pow(corner.Y-r,2)>=r*r)
                        throw new InvalidOperationException("Sub-button escapes original circle.");
            }
            if(buttons[0].Bounds.IntersectsWith(buttons[1].Bounds)||buttons[1].Bounds.IntersectsWith(buttons[2].Bounds))
                throw new InvalidOperationException("Overlapping profile actions.");
            expand.Invoke(profile,new object[]{false});
            if((bool)expanded.GetValue(profile)!||!(bool)mainCaption.GetValue(profile)!||buttons.Any(b=>b.Visible))
                throw new InvalidOperationException("Original profile caption not restored.");
        }
        // Each action closes the inline selector before opening its target.
        for(int i=0;i<3;i++)
        {
            expand.Invoke(profile,new object[]{true});
            activate.Invoke(profile,new object[]{i});
            if((bool)expanded.GetValue(profile)!)throw new InvalidOperationException("Action left inline menu open.");
        }
        Type saved=app.GetType("LP_PopovD_App.SavedDeviceAccount",true)!;
        Array entries=Array.CreateInstance(saved,2);
        entries.SetValue(Make("SavedDeviceAccount",1L,"test-a"),0);
        entries.SetValue(Make("SavedDeviceAccount",2L,"test-b"),1);
        using var chooser=(Control)Make("DeviceAccountSelector");
        var chooserType=chooser.GetType();
        chooserType.GetMethod("LoadAccounts",flags)!.Invoke(chooser,new object?[]{entries,1L});
        var canSwitch=chooserType.GetProperty("CanSwitch",flags)!;
        if((int)chooserType.GetProperty("AccountCount",flags)!.GetValue(chooser)! != 2||(bool)canSwitch.GetValue(chooser)!)throw new InvalidOperationException("Current account must not be selectable.");
        chooserType.GetMethod("SelectIndex",flags)!.Invoke(chooser,new object[]{1});
        if(!(bool)canSwitch.GetValue(chooser)!)throw new InvalidOperationException("Second account unavailable.");
        using var field=(Control)Make("CapsuleInput","Логин","",false,64);
        field.GetType().GetProperty("IsReadOnly",flags)!.SetValue(field,true);
        if(!Descendants(field).OfType<TextBox>().Single().ReadOnly)throw new InvalidOperationException("Read-only account field.");
        var rules=app.GetType("LP_PopovD_App.PhoneNumberRules",true)!.GetMethod("Normalize",flags|BindingFlags.Static)!;
        if((string)rules.Invoke(null,new object[]{"8 (900) 123-45-67"})! != "+79001234567" ||
           (string)rules.Invoke(null,new object[]{""})! != "")throw new InvalidOperationException("Phone normalization failed.");
        try{rules.Invoke(null,new object[]{"123"});throw new InvalidOperationException("Invalid phone accepted.");}
        catch(TargetInvocationException ex) when(ex.InnerException is InvalidOperationException){}
        Type drawing=app.GetType("LP_PopovD_App.ProfileSceneDrawing",true)!;
        Type screens=app.GetType("LP_PopovD_App.AppScreen",true)!;
        var fieldBounds=drawing.GetMethod("FieldBounds",flags|BindingFlags.Static)!;
        var labelBounds=drawing.GetMethod("LabelBounds",flags|BindingFlags.Static)!;
        var panel=(RectangleF)drawing.GetField("PanelBounds",flags|BindingFlags.Static)!.GetValue(null)!;
        var top=(RectangleF)fieldBounds.Invoke(null,new object[]{0,true})!;
        var bottom=(RectangleF)fieldBounds.Invoke(null,new object[]{3,true})!;
        var label=(RectangleF)labelBounds.Invoke(null,new object[]{0,true})!;
        if(top.Top<265||bottom.Bottom>610||
           Math.Abs((label.Left+top.Right)/2-(panel.Left+panel.Width/2))>.01f)
            throw new InvalidOperationException("Account details must be centered in the panel.");
        var back=(RectangleF)drawing.GetMethod("BackBounds",flags|BindingFlags.Static)!.Invoke(null,new[]{Enum.Parse(screens,"Profile")})!;
        var save=(RectangleF)drawing.GetField("SaveBounds",flags|BindingFlags.Static)!.GetValue(null)!;
        var accountBack=(RectangleF)drawing.GetMethod("BackBounds",flags|BindingFlags.Static)!.Invoke(null,new[]{Enum.Parse(screens,"Account")})!;
        if(accountBack!=back||Math.Abs(save.Left+save.Width/2-800)>.01f)
            throw new InvalidOperationException("Account back must match profile and save must be centered.");
        Type cracks=app.GetType("LP_PopovD_App.CapsuleCrackDrawing",true)!;
        float reach=(float)cracks.GetMethod("MaximumRevealPadding",flags|BindingFlags.Static)!.Invoke(null,new object[]{back.Height,1f,.45f})!;
        if(back.Top-reach<=panel.Bottom || back.Top-reach<=save.Bottom || back.Bottom+reach>800)
            throw new InvalidOperationException("Profile back cracks overlap contents or canvas edge.");
        return 15;
    }

    private static int LanguageChecks()
    {
        int initial=UiLanguage.Index;int count=0;
        try
        {
            if(UiLanguage.Names.Length!=11)throw new InvalidOperationException("Expected 11 languages.");
            for(int i=1;i<UiLanguage.Names.Length;i++)
            {
                UiLanguage.Select(i);
                if(UiLanguage.T("ДЕТАЛИ АРЕНДЫ")=="ДЕТАЛИ АРЕНДЫ"||
                   UiLanguage.T("В течение всего сеанса аренды разрешается свободно использовать весь предоставленный спортивный инвентарь в рамках тренировочного процесса.").StartsWith("В течение"))
                    throw new InvalidOperationException("Missing core translation: "+i);
                using var box=new ComboBox();box.Items.Add("Подтверждён");box.SelectedIndex=0;
                UiLocalization.Apply(box);
                if((string?)box.SelectedItem!="Подтверждён")throw new InvalidOperationException("Translated filter changed data.");
                count+=3;
            }
        }
        finally{UiLanguage.Select(initial);}
        return count;
    }

    private static int RentalDetailsChecks()
    {
        var stock=RentalInventory.Items;
        if(stock.Count!=13||stock.Sum(x=>x.Count)!=574||stock.Take(3).Any(x=>x.Count!=50)||
            stock.Skip(3).Take(2).Any(x=>x.Count!=100)||stock.Skip(5).Take(4).Any(x=>x.Count!=50)||stock.Skip(9).Take(2).Any(x=>x.Count!=10)||stock.Skip(11).Any(x=>x.Count!=2))
            throw new InvalidOperationException("Rental inventory quantities are incorrect.");
        foreach(int zone in new[]{1,2,3})
        {
            using var dialog=new TrainingBookingDialog(DateTime.Today.AddDays(1),TrainingSchedule.Slots[0],zone,"Тест",100m);
            var labels=Descendants(dialog).OfType<Label>().Select(l=>l.Text).ToArray();
            if(Descendants(dialog).OfType<ZoneDimensionsView>().Count()!=1)throw new InvalidOperationException("Zone diagram missing.");
            bool first=labels.Any(x=>x.Contains("4 × 6 м")),second=labels.Any(x=>x.Contains("4 × 10 м"));
            if(first!=((zone&1)!=0)||second!=((zone&2)!=0))throw new InvalidOperationException("Incorrect rental zone dimensions.");
            if(!new[]{"КОНУСЫ","ШАЙБЫ","ШАРИКИ","ВОРОТА","ИМИТАТОРЫ ВРАТАРЯ"}.All(name=>Descendants(dialog).OfType<Button>().Any(b=>b.Text==name))||
                !labels.Any(l=>l==100m.ToString("N2")+" ₽")||labels.Any(l=>l.Contains("учебный тариф")))
                throw new InvalidOperationException("Incorrect rental price or inventory grouping.");
            if(!Descendants(dialog).OfType<IceDetailsPage>().Single().HasScrollableContent||
                labels.Any(x=>x.Contains("Количество указано для центра"))||
                Descendants(dialog).OfType<Button>().Any(b=>b.Text.EndsWith("шт.  ›"))||
                !Descendants(dialog).OfType<Button>().Any(b=>b.Text=="ПРАВИЛА")||
                !Descendants(dialog).OfType<Button>().Any(b=>b.Text=="ПОДТВЕРДИТЬ БРОНЬ"))
                throw new InvalidOperationException("Rental confirmation or inventory is missing.");
            var rules=Descendants(dialog).OfType<Button>().Single(b=>b.Text=="ПРАВИЛА");
            // Invoke child navigation without triggering booking confirmation.
            typeof(TrainingBookingDialog).GetMethod("OpenRules",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(dialog,null);
            if(!Descendants(dialog).OfType<Label>().Any(l=>l.Text.Contains("Запрещается намеренно повреждать"))||
                !Descendants(dialog).OfType<Label>().Any(l=>l.Text.Contains("250 рублей"))||
                Descendants(dialog).OfType<RentalRulePreview>().Count()!=8)
                throw new InvalidOperationException("Rental rules missing.");
            typeof(TrainingBookingDialog).GetMethod("CloseChild",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(dialog,null);
            foreach(var category in new[]{"Конусы","Шайбы","Шарики","Ворота","Имитаторы вратаря"})
            {
                typeof(TrainingBookingDialog).GetMethod("OpenCategory",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(dialog,new object[]{category});
                if(category=="Шайбы")
                {
                    foreach(var group in new[]{"Детские","Взрослые"})
                    {
                        typeof(TrainingBookingDialog).GetMethod("OpenPuckGroup",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(dialog,new object[]{group});
                        if(Descendants(dialog).OfType<Button>().Count(b=>b.Text.EndsWith("шт.  ›"))!=3)
                            throw new InvalidOperationException("Puck age group is incorrect.");
                        typeof(TrainingBookingDialog).GetMethod("CloseChild",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(dialog,null);
                    }
                    typeof(TrainingBookingDialog).GetMethod("CloseChild",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(dialog,null);
                    continue;
                }
                var items=stock.Where(item=>item.Name.StartsWith(category,StringComparison.Ordinal)).ToArray();
                if(Descendants(dialog).OfType<Button>().Count(b=>b.Text.EndsWith("шт.  ›"))!=items.Length)
                    throw new InvalidOperationException("Category composition is incorrect.");
                foreach(var item in items)
                {
                    typeof(TrainingBookingDialog).GetMethod("OpenInventory",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(dialog,new object[]{item});
                    if(!Descendants(dialog).OfType<InventoryIllustration>().Any())
                        throw new InvalidOperationException("Inventory illustration missing.");
                    typeof(TrainingBookingDialog).GetMethod("CloseChild",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(dialog,null);
                }
                typeof(TrainingBookingDialog).GetMethod("CloseChild",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(dialog,null);
            }
        }
        return 40;
    }

    private static int DetailsViewportChecks()
    {
        using var host=new Form{ClientSize=new Size(1100,600),ShowInTaskbar=false};
        using var page=new IceDetailsPage("ДЕТАЛИ ЗАКАЗА");
        page.AddSection("ДАННЫЕ");
        string longName=string.Join(" ",Enumerable.Repeat("Длинное описание тренировочного оборудования",7));
        for(int i=0;i<12;i++)page.AddField("Поле "+i,i==11?longName:"Читаемое значение");
        var action=page.AddAction("НАЗАД",false,()=>{});
        host.Controls.Add(page);host.Show();Application.DoEvents();
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var viewport=(Panel)typeof(IceDetailsPage).GetField("scroll",flags)!.GetValue(page)!;
        var body=(Label)Descendants(page).OfType<Label>().Single(l=>l.Text==longName);
        int count=0;
        foreach(var size in new[]{new Size(1100,600),new Size(800,450),new Size(640,380)})
        {
            host.ClientSize=size;host.PerformLayout();Application.DoEvents();
            viewport.ScrollControlIntoView(body);Application.DoEvents();
            if(body.Font.Size<20||body.Height<body.Font.Height*2||body.Width>viewport.ClientSize.Width||
                !viewport.VerticalScroll.Visible||!action.Visible||action.Height<35||
                viewport.AutoScrollPosition.Y>=0)
                throw new InvalidOperationException($"Details layout/scroll failed at {size}: label {body.Size}, viewport {viewport.ClientSize}, scroll {viewport.AutoScrollPosition}.");
            using var bitmap=new Bitmap(page.Width,page.Height);
            page.DrawToBitmap(bitmap,page.ClientRectangle);
            count++;
        }
        host.Close();return count;
    }

    private static int MenuPhysicsChecks()
    {
        var p=new PointF(800,400);var v=new PointF(175,97);
        float minY=p.Y,maxY=p.Y;
        for(int i=0;i<18000;i++)
        {
            MenuPuckPhysics.Step(ref p,ref v,1f/60,null,null);
            if(!MenuPuckPhysics.Inside(p))throw new InvalidOperationException("Puck escaped rounded boards.");
            minY=Math.Min(minY,p.Y);maxY=Math.Max(maxY,p.Y);
        }
        if(minY>100||maxY<700)throw new InvalidOperationException("Puck restricted to centre lane.");
        p=new(800,400);v=new(-175,0);
        MenuPuckPhysics.Step(ref p,ref v,1f/60,new PointF(790,400),new PointF(790,400));
        if(v.X<=0)throw new InvalidOperationException("Cursor contact must repel the puck without clicks.");
        p=new(42,160);v=new(-400,-100);
        for(int i=0;i<120;i++)MenuPuckPhysics.Step(ref p,ref v,1f/60,null,null);
        if(!MenuPuckPhysics.Inside(p))throw new InvalidOperationException("Corner collision failed.");
        return 3;
    }

    private static int OfflineMediaChecks()
    {
        var assembly=typeof(Form1).Assembly;
        int checkedFiles=0;
        for(int i=0;i<8;i++)
        {
            using var stream=assembly.GetManifestResourceStream("LP_PopovD_App.Media.rule"+i+".gif")
                ??throw new InvalidOperationException("Missing offline video: "+i);
            using var image=Image.FromStream(stream,true,true);
            var dim=new System.Drawing.Imaging.FrameDimension(image.FrameDimensionsList[0]);
            int frames=image.GetFrameCount(dim);
            if(frames<20)throw new InvalidOperationException("Rule is not motion footage: "+i);
            image.SelectActiveFrame(dim,0);
            using var first=new Bitmap(image);
            image.SelectActiveFrame(dim,frames/2);
            using var second=new Bitmap(image);
            bool changed=false;
            for(int y=0;y<first.Height&&!changed;y+=7)for(int x=0;x<first.Width;x+=7)
                if(first.GetPixel(x,y)!=second.GetPixel(x,y)){changed=true;break;}
            if(!changed)throw new InvalidOperationException("Static rule clip: "+i);
            checkedFiles++;
        }
        for(int i=1;i<=4;i++)
        {
            using var stream=assembly.GetManifestResourceStream($"LP_PopovD_App.Assets.Author{i:00}.jpg")
                ??throw new InvalidOperationException("Missing author photo: "+i);
            using var photo=Image.FromStream(stream,true,true);
            if(photo.Width!=1536||photo.Height!=1536)throw new InvalidOperationException("Author photo dimensions changed.");
            checkedFiles++;
        }
        using(var info=new InformationPanel())
        {
            if(!Descendants(info).OfType<Button>().Any(b=>b.Text.Contains("ОБ АВТОРЕ"))||
                Descendants(info).OfType<PictureBox>().Any())
                throw new InvalidOperationException("Author section must be separate.");
            info.OpenAuthor();
            if(Descendants(info).OfType<PictureBox>().Count(p=>p.AccessibleName?.StartsWith("Фотография автора ")==true&&p.Image!=null)!=4)
                throw new InvalidOperationException("Author gallery must display all four images.");
            if(!Descendants(info).OfType<TeamPhotoCard>().Select(p=>p.SourceUrl).SequenceEqual(new[]{TeamPhotoCard.PpfoPhoto,TeamPhotoCard.UfoPhoto}))
                throw new InvalidOperationException("Official team photographs are missing or incorrectly ordered.");
            if(!Descendants(info).OfType<Label>().Any(l=>l.Text.Contains("Alga Cup Казань")))
                throw new InvalidOperationException("Author information missing.");
            checkedFiles+=2;
        }
        foreach(string name in new[]{"cone","puck0","puck1","puck2","ball0","ball1"})
        {
            using var stream=assembly.GetManifestResourceStream("LP_PopovD_App.Media."+name+".png")
                ??throw new InvalidOperationException("Missing offline photo: "+name);
            using var image=Image.FromStream(stream,true,true);
            using var bitmap=new Bitmap(image);
            bool transparent=false,opaque=false;
            for(int y=0;y<bitmap.Height&&!(transparent&&opaque);y+=3)
                for(int x=0;x<bitmap.Width;x+=3)
                {
                    int alpha=bitmap.GetPixel(x,y).A;
                    transparent|=alpha<20;opaque|=alpha>240;
                }
            if(!transparent||!opaque)throw new InvalidOperationException("Photo lacks transparent background or subject: "+name);
            checkedFiles++;
        }
        return checkedFiles;
    }

    private static int OrderLifecycleChecks()
    {
        var now=new DateTime(2026,12,3,8,30,0);
        var order=new HockeyOrder(Guid.NewGuid(),now.Date,0,1,"Тестов Иван","Подтверждён",100m,"test",1);
        if(OrderLifecycle.IsHistory(order,now)||!OrderLifecycle.IsHistory(order,now.AddMinutes(30))||
           OrderLifecycle.IsHistory(order with{Date=now.Date.AddDays(1)},now)||
           !OrderLifecycle.IsHistory(order with{Status="Отменён",Date=now.Date.AddDays(1)},now))
            throw new InvalidOperationException("Current/history partition incorrect.");
        return 4;
    }

    private static int CancellationAndSortingChecks()
    {
        var now=new DateTime(2026,12,3,12,0,0);
        if(CancellationPolicy.Estimate(1234.56m,now.AddHours(24),now)!=0||
           CancellationPolicy.Estimate(1234.56m,now.AddHours(24).AddSeconds(-1),now)!=246.91m||
           CancellationPolicy.Estimate(1234.56m,now.AddHours(25),now)!=0||
           CancellationPolicy.Estimate(1234.56m,now,now)!=0)
            throw new InvalidOperationException("Cancellation boundary or rounding incorrect.");
        var actor=new HockeyActor(1,"test","user","Тестов","Иван","","test@example.invalid");
        var order=new HockeyOrder(Guid.NewGuid(),DateTime.Today.AddDays(1),0,1,"Тестов Иван","Новый",19999999999.98m,"test",1);
        using var host=new Form{ClientSize=new Size(1100,650),ShowInTaskbar=false};
        using var panel=new OrdersPanel("test",true,initialSnapshot:(actor,new[]{order})){Dock=DockStyle.Fill};
        host.Controls.Add(panel);host.Show();Application.DoEvents();
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var grid=(DataGridView)typeof(OrdersPanel).GetField("grid",flags)!.GetValue(panel)!;
        if(grid.Columns[6].Width<TextRenderer.MeasureText(order.Price.ToString("N2"),grid.Font).Width+14)
            throw new InvalidOperationException("Price column clips value.");
        var field=(int)typeof(OrdersPanel).GetField("sortCount",flags)!.GetValue(panel)!;
        if(field!=1)throw new InvalidOperationException("Sorting must start with one criterion.");
        var add=Descendants(panel).OfType<Button>().Single(x=>x.Text=="Добавить сортировку");
        add.PerformClick();Application.DoEvents();
        if((int)typeof(OrdersPanel).GetField("sortCount",flags)!.GetValue(panel)! !=2)
            throw new InvalidOperationException("Add sorting failed.");
        var remove=Descendants(panel).OfType<Button>().Single(x=>x.Text=="Убрать сортировку");
        remove.PerformClick();
        if((int)typeof(OrdersPanel).GetField("sortCount",flags)!.GetValue(panel)! !=1)
            throw new InvalidOperationException("Remove sorting failed.");
        host.Close();return 5;
    }

    private static int EmbeddedSectionChecks()
    {
        using var form=new Form1();
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var screen=typeof(Form1).GetField("screen",flags)!;
        var back=typeof(Form1).GetProperty("BackTarget",flags)!;
        screen.SetValue(form,AppScreen.PasswordChange);
        if((AppScreen)back.GetValue(form)! != AppScreen.Account)throw new InvalidOperationException("Password back target.");
        screen.SetValue(form,AppScreen.VerifyContact);
        if((AppScreen)back.GetValue(form)! != AppScreen.Account)throw new InvalidOperationException("Contact back target.");
        screen.SetValue(form,AppScreen.Orders);
        if((AppScreen)back.GetValue(form)! != AppScreen.Menu)throw new InvalidOperationException("Orders back target.");
        using var pass=new PasswordChangePanel(new DeviceAccountSessions(),1L,new PasswordRecoveryContacts("test@example.invalid","+79000000001"));
        if(pass.IsBusy)throw new InvalidOperationException("Password change must be embedded and idle.");
        var actor=new HockeyActor(1,"test","user","Иванов","Иван","","test@example.invalid");
        var order=new HockeyOrder(Guid.NewGuid(),DateTime.Today.AddDays(1),0,1,"Иванов Иван","Новый",100m,"test",1);
        using var panel=new OrdersPanel("test",true,initialSnapshot:(actor,new[]{order}));
        var buttons=Descendants(panel).OfType<Button>().Select(b=>b.Text).ToArray();
        if(!buttons.Contains("Детали заказа")||buttons.Contains("Подтвердить получение")||buttons.Contains("Изменить арендатора"))
            throw new InvalidOperationException("Customer orders actions incorrect.");
        if(OrderQuery.Apply(new[]{order},new OrderFilter(order.Id.ToString()),Array.Empty<OrderSort>(),1).Count!=0||
           OrderQuery.Apply(new[]{order},new OrderFilter("Иванов"),Array.Empty<OrderSort>(),1).Count!=0||
           OrderQuery.Apply(new[]{order},new OrderFilter(order.Date.ToString("dd.MM.yyyy")),Array.Empty<OrderSort>(),1).Count!=1)
            throw new InvalidOperationException("Customer order search scope incorrect.");
        using var info=new InformationPanel();
        var captions=Descendants(info).OfType<Label>().Select(l=>l.Text).ToArray();
        if(captions.Any(x=>x.Contains("Техника катания"))||!captions.Any(x=>x.Contains("имитатором вратаря")))
            throw new InvalidOperationException("Training information incorrect.");
        return 7;
    }

    private static int AccountSelectorPopupLifetime()
    {
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        using var host=new Form{ClientSize=new Size(780,480),ShowInTaskbar=false,StartPosition=FormStartPosition.CenterScreen};
        using var picker=new DeviceAccountSelector{Bounds=new Rectangle(80,60,590,66)};
        var accounts=new[]{new SavedDeviceAccount(1,"user"){Role="user"},
            new SavedDeviceAccount(2,"manager"){Role="manager"},new SavedDeviceAccount(3,"admin"){Role="administrator"}};
        host.Controls.Add(picker);host.Show();Application.DoEvents();
        picker.LoadAccounts(accounts,1);
        var type=typeof(DeviceAccountSelector);
        var open=type.GetMethod("OpenPopup",flags)!;var close=type.GetMethod("ClosePopup",flags)!;
        var popupField=type.GetField("popup",flags)!;
        var listField=type.GetField("popupList",flags)!;
        int count=0;
        ToolStripDropDown? first=null;
        for(int i=0;i<20;i++)
        {
            open.Invoke(picker,null);
            var drop=(ToolStripDropDown)popupField.GetValue(picker)!;
            var list=(ListBox)listField.GetValue(picker)!;
            first??=drop;
            if(!ReferenceEquals(first,drop)||drop.IsDisposed||!drop.Visible||list.IsDisposed)
                throw new InvalidOperationException("Popup must be live and reused.");
            switch(i%5)
            {
                case 0: close.Invoke(picker,null);break;
                case 1: drop.Close(ToolStripDropDownCloseReason.AppClicked);break;
                case 2: picker.LoadAccounts(accounts,1);break;
                case 3: picker.Visible=false;picker.Visible=true;break;
                case 4: picker.Enabled=false;picker.Enabled=true;break;
            }
            Application.DoEvents();
            if(drop.IsDisposed||drop.Visible||list.IsDisposed)
                throw new InvalidOperationException("Closing a popup must not dispose its controls.");
            count++;
        }
        open.Invoke(picker,null);
        var final=(ToolStripDropDown)popupField.GetValue(picker)!;
        picker.Dispose();Application.DoEvents();
        if(!final.IsDisposed)throw new InvalidOperationException("Selector must dispose the owned popup.");
        host.Close();
        return count+1;
    }

    private static int AccountSelectorVisuals()
    {
        using var picker=new DeviceAccountSelector();
        var accounts=new[]{new SavedDeviceAccount(1,"user"){Role="user"},
            new SavedDeviceAccount(2,"manager"){Role="manager"},new SavedDeviceAccount(3,"admin"){Role="administrator"}};
        picker.LoadAccounts(accounts,1);
        picker.Size=new Size(590,66);
        picker.SetScale(1);
        using var bitmap=new Bitmap(590,66);
        picker.DrawToBitmap(bitmap,picker.ClientRectangle);
        if(picker.AccountCount!=3||picker.CanSwitch)throw new InvalidOperationException("Selector current-account state.");
        picker.SelectIndex(1);
        if(!picker.CanSwitch||picker.SelectedAccount?.Role!="manager")throw new InvalidOperationException("Selector lost role.");
        picker.SelectIndex(2);
        if(picker.SelectedAccount?.Role!="administrator")throw new InvalidOperationException("Selector lost administrator role.");
        return 3;
    }

    private static int ProfileEditState()
    {
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        using var form=new Form1();
        Type type=typeof(Form1);
        var fields=(Array)type.GetField("profileFields",flags)!.GetValue(form)!;
        var button=(Button)type.GetField("profileSave",flags)!.GetValue(form)!;
        var edits=fields.Cast<Control>().Select(c=>Descendants(c).OfType<TextBox>().Single()).ToArray();
        if(edits.Any(e=>!e.ReadOnly)||button.Text!="РЕДАКТИРОВАТЬ")
            throw new InvalidOperationException("Profile must initially be read-only.");
        type.GetField("profileOriginal",flags)!.SetValue(form,edits.Select(e=>e.Text).ToArray());
        var set=type.GetMethod("SetProfileEditing",flags)!;
        set.Invoke(form,new object[]{true});
        if(edits.Any(e=>e.ReadOnly)||button.Text!="РЕДАКТИРОВАТЬ")
            throw new InvalidOperationException("Edit mode did not unlock the fields.");
        string original=edits[0].Text;
        edits[0].Text="Тест";
        if(button.Text!="СОХРАНИТЬ")throw new InvalidOperationException("Dirty profile must show Save.");
        edits[0].Text=original;
        if(button.Text!="РЕДАКТИРОВАТЬ")throw new InvalidOperationException("Reverting all edits must restore Edit.");
        set.Invoke(form,new object[]{false});
        if(edits.Any(e=>!e.ReadOnly))throw new InvalidOperationException("Profile must relock after save.");
        var account=(Array)type.GetField("accountFields",flags)!.GetValue(form)!;
        if(account.Length!=4||account.Cast<Control>().SelectMany(Descendants).OfType<TextBox>().Any(e=>!e.ReadOnly))
            throw new InvalidOperationException("Account data including password notice must be read-only.");
        var accountEdit=type.GetMethod("SetAccountEditing",flags)!;
        accountEdit.Invoke(form,new object[]{true});
        var accountEdits=account.Cast<Control>().Select(c=>Descendants(c).OfType<TextBox>().Single()).ToArray();
        if(accountEdits.Take(3).Any(e=>e.ReadOnly)||!accountEdits[3].ReadOnly)
            throw new InvalidOperationException("Account editing must never unlock password notice.");
        accountEdit.Invoke(form,new object[]{false});
        return 7;
    }

    private static int DeviceSessionPersistence()
    {
        // Real DPAPI and filesystem, synthetic account records only. No database or production vault.
        Assembly app=typeof(Form1).Assembly;
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        Type type=app.GetType("LP_PopovD_App.DeviceAccountSessions",true)!;
        Type entry=type.GetNestedType("Entry",BindingFlags.NonPublic)!;
        Type vault=type.GetNestedType("Vault",BindingFlags.NonPublic)!;
        string folder=Path.Combine(Path.GetTempPath(),"hockey-session-test-"+Guid.NewGuid().ToString("N"));
        string path=Path.Combine(folder,"sessions.dat");
        string cs="Host=localhost;Port=5432;Database=hockey_test;Username=test";
        object Make()=>Activator.CreateInstance(type,flags,null,new object?[]{path,cs},CultureInfo.InvariantCulture)!;
        object NewEntry(long id,string login)=>Activator.CreateInstance(entry,flags,null,new object[]{id,login,System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)},CultureInfo.InvariantCulture)!;
        var entries=(System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(entry))!;
        entries.Add(NewEntry(1,"test-user"));entries.Add(NewEntry(2,"test-manager"));entries.Add(NewEntry(3,"test-admin"));
        object State(long? id,int version)=>Activator.CreateInstance(vault,flags,null,new object?[]{Guid.NewGuid(),entries,id,version},CultureInfo.InvariantCulture)!;
        var save=type.GetMethod("Save",flags)!;
        var active=type.GetProperty("ActiveAccountId",flags)!;
        var accounts=type.GetProperty("Accounts",flags)!;
        int Count(object store)=>((System.Collections.IEnumerable)accounts.GetValue(store)!).Cast<object>().Count();
        try
        {
            object first=Make();
            save.Invoke(first,new[]{State(1,2)});
            object restarted=Make();
            if((long?)active.GetValue(restarted)!=1||Count(restarted)!=3)throw new InvalidOperationException("Restart lost active account or saved list.");
            // Run outside the WinForms SynchronizationContext: blocking the UI
            // thread while an awaited continuation targets it would deadlock.
            bool activated=Task.Run(async()=>await (Task<bool>)type.GetMethod("SetActiveAsync",flags)!.Invoke(restarted,new object[]{2L})!)
                .GetAwaiter().GetResult();
            if(!activated)throw new InvalidOperationException("Could not save active selection.");
            object switched=Make();
            if((long?)active.GetValue(switched)!=2||Count(switched)!=3)throw new InvalidOperationException("Switch did not persist.");
            // Returning to entry keeps every account and clears only the active ID.
            Task.Run(async()=>await (Task)type.GetMethod("DeactivateAsync",flags)!.Invoke(switched,null)!)
                .GetAwaiter().GetResult();
            object signedOut=Make();
            if(active.GetValue(signedOut)!=null||Count(signedOut)!=3)throw new InvalidOperationException("Returning to entry must retain accounts without auto-activation.");
            bool reselected=Task.Run(async()=>await (Task<bool>)type.GetMethod("SetActiveAsync",flags)!.Invoke(signedOut,new object[]{3L})!)
                .GetAwaiter().GetResult();
            object managerOrAdmin=Make();
            if(!reselected||(long?)active.GetValue(managerOrAdmin)!=3||Count(managerOrAdmin)!=3)
                throw new InvalidOperationException("Changing role after returning to entry lost another account.");
            save.Invoke(signedOut,new[]{State(null,1)});
            object legacy=Make();
            if((long?)active.GetValue(legacy)!=1||Count(legacy)!=3)throw new InvalidOperationException("Legacy session migration failed.");
            byte[] encrypted=File.ReadAllBytes(path);
            if(System.Text.Encoding.UTF8.GetString(encrypted).Contains("test-user"))throw new InvalidOperationException("Plaintext login in session vault.");
            File.WriteAllBytes(path,new byte[]{1,2,3,4});
            object corrupt=Make();
            if(active.GetValue(corrupt)!=null||Count(corrupt)!=0)throw new InvalidOperationException("Corrupt vault restored an account.");
            return 5;
        }
        finally{if(Directory.Exists(folder))Directory.Delete(folder,true);}
    }

    private static int ShapedTransitionSnapshot()
    {
        const BindingFlags flags=BindingFlags.Static|BindingFlags.NonPublic;
        var draw=typeof(Form1).GetMethod("DrawControlSnapshot",flags)!;
        using var target=new Bitmap(150,150);
        using var tile=new Bitmap(100,100);
        using(var g=Graphics.FromImage(tile))g.Clear(Color.Blue);
        using(var g=Graphics.FromImage(target))
        {
            g.Clear(Color.White);
            using var circle=new System.Drawing.Drawing2D.GraphicsPath();
            circle.AddEllipse(0,0,100,100);
            using var region=new Region(circle);
            draw.Invoke(null,new object[]{g,tile,new Rectangle(25,25,100,100),region});
        }
        if(target.GetPixel(26,26).ToArgb()!=Color.White.ToArgb()||
           target.GetPixel(75,75).ToArgb()!=Color.Blue.ToArgb()||
           target.GetPixel(123,123).ToArgb()!=Color.White.ToArgb())
            throw new InvalidOperationException("Transition snapshot lost circular clipping.");
        return 1;
    }

    private static int ScheduleNavigation()
    {
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        using var form=new Form1();
        Type type=typeof(Form1),screenType=type.Assembly.GetType("LP_PopovD_App.AppScreen",true)!;
        var screen=type.GetField("screen",flags)!;
        screen.SetValue(form,Enum.Parse(screenType,"Menu"));
        if(type.GetProperty("BackTarget",flags)!.GetValue(form)!.ToString()!="Entry")
            throw new InvalidOperationException("Returning from the menu must target Entry.");
        screen.SetValue(form,Enum.Parse(screenType,"Registration"));
        if(type.GetProperty("BackTarget",flags)!.GetValue(form)!.ToString()!="RegistrationProfile")
            throw new InvalidOperationException("Registration must return to the in-app profile.");
        screen.SetValue(form,Enum.Parse(screenType,"RegistrationProfile"));
        if(type.GetProperty("BackTarget",flags)!.GetValue(form)!.ToString()!="Entry")
            throw new InvalidOperationException("Registration profile must return to Entry.");
        var fields=(Array)type.GetField("registrationFields",flags)!.GetValue(form)!;
        if(fields.Length!=4)throw new InvalidOperationException("Registration profile must include phone.");
        var phone=(Control)fields.GetValue(3)!;
        var edit=Descendants(phone).OfType<TextBox>().Single();
        edit.Text="8";
        if(edit.Text!="+7")throw new InvalidOperationException("Russian trunk prefix must convert immediately.");
        edit.Text="89001234567";
        if(edit.Text!="+7 900 123 45 67")throw new InvalidOperationException("Russian phone format is not applied.");
        var saved=(Control)type.GetField("loginSavedAccountsButton",flags)!.GetValue(form)!;
        if(saved.Text!="СОХРАНЁННЫЕ АККАУНТЫ")throw new InvalidOperationException("Saved account access must remain available on Login.");
        return 7;
    }

    private static IEnumerable<Control> Descendants(Control root)
    {
        yield return root;
        foreach (Control child in root.Controls)
            foreach (Control item in Descendants(child)) yield return item;
    }
}
