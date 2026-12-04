namespace LP_PopovD_App
{
    // Translation keys are separate from booking data and database values.
    internal static class UiLanguage
    {
        internal static readonly string[] Names={"Русский","English","简体中文","हिन्दी","Español","العربية","Français","বাংলা","Português","Bahasa Indonesia","اردو"};
        private static readonly string PathName=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TerritoryHockey","language.txt");
        internal static int Index{get;private set;}=Load();
        private static int Load(){try{return int.TryParse(File.ReadAllText(PathName),out int value)?Math.Clamp(value,0,Names.Length-1):0;}catch{return 0;}}
        internal static void Select(int index)
        {
            Index=Math.Clamp(index,0,Names.Length-1);
            try{Directory.CreateDirectory(Path.GetDirectoryName(PathName)!);File.WriteAllText(PathName,Index.ToString());}catch(IOException){}catch(UnauthorizedAccessException){}
        }
        private static readonly string[][] Rows=
        {
            new[]{"ВОЙТИ","SIGN IN","登录","साइन इन","INICIAR SESIÓN","تسجيل الدخول","CONNEXION","সাইন ইন","ENTRAR","MASUK","سائن ان"},
            new[]{"ЗАРЕГИСТРИРОВАТЬСЯ","REGISTER","注册","पंजीकरण","REGISTRARSE","إنشاء حساب","S'INSCRIRE","নিবন্ধন","REGISTRAR","DAFTAR","رجسٹر کریں"},
            new[]{"ЗАКАЗАТЬ АРЕНДУ","BOOK TRAINING","预订训练","प्रशिक्षण बुक करें","RESERVAR","حجز التدريب","RÉSERVER","প্রশিক্ষণ বুক করুন","RESERVAR TREINO","PESAN LATIHAN","تربیت بک کریں"},
            new[]{"ВСЕ ЗАКАЗЫ","ALL ORDERS","全部订单","सभी बुकिंग","TODAS LAS RESERVAS","كل الحجوزات","TOUTES LES RÉSERVATIONS","সব বুকিং","TODAS AS RESERVAS","SEMUA PESANAN","تمام بکنگ"},
            new[]{"ПРОФИЛЬ","PROFILE","个人资料","प्रोफ़ाइल","PERFIL","الملف الشخصي","PROFIL","প্রোফাইল","PERFIL","PROFIL","پروفائل"},
            new[]{"ИНФОРМАЦИЯ","INFORMATION","信息","जानकारी","INFORMACIÓN","المعلومات","INFORMATIONS","তথ্য","INFORMAÇÕES","INFORMASI","معلومات"},
            new[]{"РАСПИСАНИЕ ЗАНЯТИЙ","SCHEDULE","课程时间表","समय सारणी","HORARIO","الجدول","HORAIRES","সময়সূচি","HORÁRIOS","JADWAL","اوقات"},
            new[]{"РАСПИСАНИЕ","SCHEDULE","时间表","समय सारणी","HORARIO","الجدول","HORAIRES","সময়সূচি","HORÁRIOS","JADWAL","اوقات"},
            new[]{"МОИ ЗАКАЗЫ","MY BOOKINGS","我的预订","मेरी बुकिंग","MIS RESERVAS","حجوزاتي","MES RÉSERVATIONS","আমার বুকিং","MINHAS RESERVAS","PESANAN SAYA","میری بکنگ"},
            new[]{"УЧЁТНЫЕ ЗАПИСИ","ACCOUNTS","账户","खाते","CUENTAS","الحسابات","COMPTES","অ্যাকাউন্ট","CONTAS","AKUN","اکاؤنٹس"},
            new[]{"НАЗАД","BACK","返回","वापस","ATRÁS","رجوع","RETOUR","ফিরে যান","VOLTAR","KEMBALI","واپس"},
            new[]{"КО ВХОДУ","SIGN-IN SCREEN","返回登录","लॉगिन पर जाएँ","VOLVER AL ACCESO","العودة للدخول","ÉCRAN DE CONNEXION","লগইন পৃষ্ঠা","TELA DE LOGIN","LAYAR MASUK","لاگ ان صفحہ"},
            new[]{"ПРИСЛАТЬ КОД В SMS","SEND SMS CODE","发送短信验证码","SMS कोड भेजें","ENVIAR CÓDIGO SMS","إرسال رمز SMS","ENVOYER LE CODE SMS","এসএমএস কোড পাঠান","ENVIAR CÓDIGO SMS","KIRIM KODE SMS","SMS کوڈ بھیجیں"},
            new[]{"ПРИСЛАТЬ КОД НА ЭЛ. ПОЧТУ","SEND EMAIL CODE","发送邮件验证码","ईमेल कोड भेजें","ENVIAR CÓDIGO POR CORREO","إرسال رمز البريد","ENVOYER LE CODE PAR E-MAIL","ইমেল কোড পাঠান","ENVIAR CÓDIGO POR E-MAIL","KIRIM KODE EMAIL","ای میل کوڈ بھیجیں"},
            new[]{"СОХРАНЁННЫЕ АККАУНТЫ","SAVED ACCOUNTS","已保存账户","सहेजे गए खाते","CUENTAS GUARDADAS","الحسابات المحفوظة","COMPTES ENREGISTRÉS","সংরক্ষিত অ্যাকাউন্ট","CONTAS SALVAS","AKUN TERSIMPAN","محفوظ اکاؤنٹس"},
            new[]{"ДЕТАЛИ АРЕНДЫ","RENTAL DETAILS","租用详情","किराये का विवरण","DETALLES DE ALQUILER","تفاصيل الاستئجار","DÉTAILS DE LOCATION","ভাড়ার বিবরণ","DETALHES DA LOCAÇÃO","DETAIL SEWA","کرائے کی تفصیلات"},
            new[]{"ВРЕМЯ И ТРЕНИРОВОЧНАЯ ЗОНА","TIME AND TRAINING AREA","时间与训练区","समय और प्रशिक्षण क्षेत्र","HORA Y ZONA DE ENTRENAMIENTO","الوقت ومنطقة التدريب","HEURE ET ZONE D'ENTRAÎNEMENT","সময় ও প্রশিক্ষণ এলাকা","HORÁRIO E ÁREA DE TREINO","WAKTU DAN AREA LATIHAN","وقت اور تربیتی علاقہ"},
            new[]{"Дата","Date","日期","तारीख","Fecha","التاريخ","Date","তারিখ","Data","Tanggal","تاریخ"},
            new[]{"Сеанс","Session","场次","सत्र","Sesión","الحصة","Séance","সেশন","Sessão","Sesi","سیشن"},
            new[]{"Зона","Area","区域","क्षेत्र","Zona","المنطقة","Zone","এলাকা","Área","Area","علاقہ"},
            new[]{"Зона 1","Area 1","区域 1","क्षेत्र 1","Zona 1","المنطقة 1","Zone 1","এলাকা ১","Área 1","Area 1","علاقہ 1"},
            new[]{"Зона 2","Area 2","区域 2","क्षेत्र 2","Zona 2","المنطقة 2","Zone 2","এলাকা ২","Área 2","Area 2","علاقہ 2"},
            new[]{"Общая площадь","Total area","总面积","कुल क्षेत्रफल","Superficie total","المساحة الإجمالية","Surface totale","মোট ক্ষেত্রফল","Área total","Luas total","کل رقبہ"},
            new[]{"ПРАВИЛА","RULES","规则","नियम","NORMAS","القواعد","RÈGLES","নিয়ম","REGRAS","ATURAN","قواعد"},
            new[]{"ПРАВИЛА АРЕНДЫ","RENTAL RULES","租用规则","किराये के नियम","NORMAS DE ALQUILER","قواعد الاستئجار","RÈGLES DE LOCATION","ভাড়ার নিয়ম","REGRAS DE LOCAÇÃO","ATURAN SEWA","کرائے کے قواعد"},
            new[]{"Отмена бронирования","Cancellation","取消预订","बुकिंग रद्द करना","Cancelación","إلغاء الحجز","Annulation","বাতিলকরণ","Cancelamento","Pembatalan","منسوخی"},
            new[]{"Арендатор","Customer","租用人","ग्राहक","Cliente","المستأجر","Locataire","ভাড়াটে","Locatário","Penyewa","کرایہ دار"},
            new[]{"Стоимость","Price","价格","मूल्य","Precio","السعر","Prix","মূল্য","Preço","Harga","قیمت"},
            new[]{"Не указана","Not specified","未注明","निर्दिष्ट नहीं","No especificado","غير محدد","Non précisé","উল্লেখ নেই","Não especificado","Tidak ditentukan","درج نہیں"},
            new[]{"СПОРТИВНЫЙ ИНВЕНТАРЬ","SPORTS EQUIPMENT","运动器材","खेल उपकरण","MATERIAL DEPORTIVO","المعدات الرياضية","ÉQUIPEMENT SPORTIF","ক্রীড়া সরঞ্জাম","EQUIPAMENTO ESPORTIVO","PERALATAN OLAHRAGA","کھیلوں کا سامان"},
            new[]{"Комплект на одну тренировочную зону","Equipment per area","每个训练区的器材","प्रति क्षेत्र उपकरण","Material por zona","معدات كل منطقة","Équipement par zone","প্রতি এলাকার সরঞ্জাম","Equipamento por área","Peralatan per area","فی علاقہ سامان"},
            new[]{"КОНУСЫ","CONES","训练锥","कोन","CONOS","الأقماع","CÔNES","কোন","CONES","KERUCUT","کون"},
            new[]{"ШАЙБЫ","PUCKS","冰球","पक","DISCOS","أقراص الهوكي","PALETS","পাক","DISCOS","PUK","پک"},
            new[]{"ШАРИКИ","BALLS","训练球","गेंदें","PELOTAS","الكرات","BALLES","বল","BOLAS","BOLA","گیندیں"},
            new[]{"ВОРОТА","GOALS","球门","गोल","PORTERÍAS","المرمى","BUTS","গোলপোস্ট","GOLS","GAWANG","گول"},
            new[]{"ИМИТАТОРЫ ВРАТАРЯ","GOALIE TARGETS","守门员靶","गोलकीपर लक्ष्य","DIANAS DE PORTERO","أهداف حارس المرمى","CIBLES DE GARDIEN","গোলরক্ষক লক্ষ্য","ALVOS DE GOLEIRO","TARGET PENJAGA GAWANG","گول کیپر ہدف"},
            new[]{"ДЕТСКИЕ","JUNIOR","儿童","बच्चों के लिए","INFANTILES","للأطفال","JUNIOR","শিশু","INFANTIL","ANAK-ANAK","بچوں کے لیے"},
            new[]{"ВЗРОСЛЫЕ","SENIOR","成人","वयस्कों के लिए","ADULTOS","للبالغين","ADULTE","প্রাপ্তবয়স্ক","ADULTO","DEWASA","بالغوں کے لیے"},
            new[]{"ПОДТВЕРДИТЬ БРОНЬ","CONFIRM BOOKING","确认预订","बुकिंग की पुष्टि","CONFIRMAR RESERVA","تأكيد الحجز","CONFIRMER LA RÉSERVATION","বুকিং নিশ্চিত করুন","CONFIRMAR RESERVA","KONFIRMASI PESANAN","بکنگ کی تصدیق"},
            new[]{"Количество","Quantity","数量","मात्रा","Cantidad","الكمية","Quantité","পরিমাণ","Quantidade","Jumlah","تعداد"},
            new[]{"Тип","Type","类型","प्रकार","Tipo","النوع","Type","ধরন","Tipo","Jenis","قسم"},
            new[]{"Материал","Material","材质","सामग्री","Material","المادة","Matériau","উপাদান","Material","Bahan","مواد"},
            new[]{"Размеры","Dimensions","尺寸","आयाम","Dimensiones","الأبعاد","Dimensions","মাত্রা","Dimensões","Dimensi","ابعاد"},
            new[]{"Масса","Weight","重量","वज़न","Peso","الوزن","Masse","ওজন","Massa","Berat","وزن"},
            new[]{"Справочные данные","Reference data","参考资料","संदर्भ जानकारी","Datos de referencia","بيانات مرجعية","Données de référence","তথ্যসূত্র","Dados de referência","Data referensi","حوالہ جاتی معلومات"},
            new[]{"ОТКРЫТЬ ИСТОЧНИК","OPEN SOURCE","打开来源","स्रोत खोलें","ABRIR FUENTE","فتح المصدر","OUVRIR LA SOURCE","উৎস খুলুন","ABRIR FONTE","BUKA SUMBER","ماخذ کھولیں"},
            new[]{"Конус","Cone","训练锥","कोन","Cono","مخروط","Cône","কোন","Cone","Kerucut","کون"},
            new[]{"см","cm","厘米","सेमी","cm","سم","cm","সেমি","cm","cm","سینٹی میٹر"},
            new[]{"м","m","米","मी","m","م","m","মি","m","m","میٹر"},
            new[]{"м²","m²","平方米","मी²","m²","م²","m²","বর্গমিটার","m²","m²","مربع میٹر"},
            new[]{"масштабная иллюстрация","scale illustration","比例示意图","पैमाने का चित्र","ilustración a escala","رسم بمقياس","illustration à l'échelle","স্কেল চিত্র","ilustração em escala","ilustrasi berskala","پیمانے کی تصویر"},
            new[]{"Схема в масштабе · вид сверху","Scale plan · top view","比例平面图 · 俯视","मापानुसार योजना · ऊपर से","Plano a escala · vista superior","مخطط بمقياس · منظر علوي","Plan à l'échelle · vue de dessus","স্কেল নকশা · উপর থেকে","Planta em escala · vista superior","Denah berskala · tampak atas","پیمانے کا نقشہ · اوپر سے"},
            new[]{"ТЕРРИТОРИЯ ХОККЕЯ","HOCKEY TERRITORY","冰球天地","हॉकी क्षेत्र","TERRITORIO HOCKEY","إقليم الهوكي","TERRITOIRE DU HOCKEY","হকি অঞ্চল","TERRITÓRIO DO HÓQUEI","WILAYAH HOKI","ہاکی کا علاقہ"},
            new[]{"ОБ АВТОРЕ ПРИЛОЖЕНИЯ","ABOUT THE AUTHOR","关于作者","लेखक के बारे में","SOBRE EL AUTOR","عن المؤلف","À PROPOS DE L'AUTEUR","লেখক সম্পর্কে","SOBRE O AUTOR","TENTANG PENULIS","مصنف کے بارے میں"},
            new[]{"ОБ АВТОРЕ","ABOUT THE AUTHOR","关于作者","लेखक के बारे में","SOBRE EL AUTOR","عن المؤلف","À PROPOS DE L'AUTEUR","লেখক সম্পর্কে","SOBRE O AUTOR","TENTANG PENULIS","مصنف کے بارے میں"},
            new[]{"НАЗАД В ГЛАВНОЕ МЕНЮ","MAIN MENU","返回主菜单","मुख्य मेनू","MENÚ PRINCIPAL","القائمة الرئيسية","MENU PRINCIPAL","মূল মেনু","MENU PRINCIPAL","MENU UTAMA","مرکزی مینو"},
            new[]{"НАЗАД К ИНФОРМАЦИИ","BACK TO INFORMATION","返回信息","जानकारी पर वापस","VOLVER A INFORMACIÓN","العودة للمعلومات","RETOUR AUX INFORMATIONS","তথ্যে ফিরুন","VOLTAR ÀS INFORMAÇÕES","KEMBALI KE INFORMASI","معلومات پر واپس"},
            new[]{"Конусы высокие","Tall cones","高训练锥","ऊँचे कोन","Conos altos","أقماع طويلة","Cônes hauts","উঁচু কোন","Cones altos","Kerucut tinggi","اونچے کون"},
            new[]{"Конусы средние","Medium cones","中训练锥","मध्यम कोन","Conos medianos","أقماع متوسطة","Cônes moyens","মাঝারি কোন","Cones médios","Kerucut sedang","درمیانے کون"},
            new[]{"Конусы низкие","Low cones","低训练锥","छोटे कोन","Conos bajos","أقماع قصيرة","Cônes bas","নিচু কোন","Cones baixos","Kerucut rendah","چھوٹے کون"},
            new[]{"Шайбы стандартные","Standard pucks","标准冰球","मानक पक","Discos estándar","أقراص قياسية","Palets standard","সাধারণ পাক","Discos padrão","Puk standar","معیاری پک"},
            new[]{"Шайбы тяжёлые","Heavy pucks","加重冰球","भारी पक","Discos pesados","أقراص ثقيلة","Palets lourds","ভারী পাক","Discos pesados","Puk berat","بھاری پک"},
            new[]{"Шайбы лёгкие","Light pucks","轻量冰球","हल्के पक","Discos ligeros","أقراص خفيفة","Palets légers","হালকা পাক","Discos leves","Puk ringan","ہلکے پک"},
            new[]{"Шарики для дриблинга","Stickhandling balls","控球训练球","स्टिक नियंत्रण गेंदें","Pelotas de manejo","كرات التحكم بالعصا","Balles de maniement","স্টিক নিয়ন্ত্রণের বল","Bolas de condução","Bola latihan stik","اسٹک کنٹرول کی گیندیں"},
            new[]{"Ворота хоккейные","Hockey goals","冰球球门","हॉकी गोल","Porterías de hockey","مرمى الهوكي","Buts de hockey","হকি গোলপোস্ট","Gols de hóquei","Gawang hoki","ہاکی گول"},
            new[]{"Имитаторы вратаря","Goalie targets","守门员靶","गोलकीपर लक्ष्य","Dianas de portero","أهداف حارس المرمى","Cibles de gardien","গোলরক্ষক লক্ষ্য","Alvos de goleiro","Target penjaga gawang","گول کیپر ہدف"},
            new[]{"Детские","Junior","儿童","बच्चों के लिए","Infantiles","للأطفال","Junior","শিশু","Infantil","Anak-anak","بچوں کے لیے"},
            new[]{"Взрослые","Senior","成人","वयस्कों के लिए","Adultos","للبالغين","Adulte","প্রাপ্তবয়স্ক","Adulto","Dewasa","بالغوں کے لیے"},
            new[]{"Деревянные","Wooden","木制","लकड़ी","De madera","خشبية","En bois","কাঠের","De madeira","Kayu","لکڑی کے"},
            new[]{"Стальные","Steel","钢制","स्टील","De acero","فولاذية","En acier","ইস্পাতের","De aço","Baja","اسٹیل کے"},
            new[]{"Тренировочные","Training","训练用","प्रशिक्षण","Entrenamiento","تدريب","Entraînement","প্রশিক্ষণ","Treino","Latihan","تربیتی"},
            new[]{"шт.","pcs","件","नग","uds.","قطعة","pièces","টি","unid.","buah","عدد"},
            new[]{"минут","minutes","分钟","मिनट","minutos","دقيقة","minutes","মিনিট","minutos","menit","منٹ"},
            new[]{"Фото-пример: ","Example photo: ","示例照片：","उदाहरण फोटो: ","Foto de ejemplo: ","صورة نموذجية: ","Photo d'exemple :","নমুনা ছবি:","Foto de exemplo:","Contoh foto:","نمونہ تصویر:"}
        };
        private static readonly string[][] ExtraRows=
        {
            new[]{"ЗАПОМНИТЬ МЕНЯ","REMEMBER ME","记住我","मुझे याद रखें","RECORDARME","تذكرني","SE SOUVENIR DE MOI","আমাকে মনে রাখুন","LEMBRAR-ME","INGAT SAYA","مجھے یاد رکھیں"},
            new[]{"ВВЕДИТЕ ЛОГИН","ENTER USERNAME","输入用户名","यूज़रनेम दर्ज करें","INTRODUCIR USUARIO","أدخل اسم المستخدم","SAISIR L'IDENTIFIANT","ব্যবহারকারীর নাম লিখুন","DIGITE O USUÁRIO","MASUKKAN NAMA PENGGUNA","صارف نام درج کریں"},
            new[]{"ВВЕДИТЕ ПАРОЛЬ","ENTER PASSWORD","输入密码","पासवर्ड दर्ज करें","INTRODUCIR CONTRASEÑA","أدخل كلمة المرور","SAISIR LE MOT DE PASSE","পাসওয়ার্ড লিখুন","DIGITE A SENHA","MASUKKAN KATA SANDI","پاس ورڈ درج کریں"},
            new[]{"ВВЕДИТЕ ЭЛЕКТРОННУЮ ПОЧТУ","ENTER EMAIL","输入电子邮箱","ईमेल दर्ज करें","INTRODUCIR CORREO","أدخل البريد الإلكتروني","SAISIR L'E-MAIL","ইমেল লিখুন","DIGITE O E-MAIL","MASUKKAN EMAIL","ای میل درج کریں"},
            new[]{"ВВЕДИТЕ КОД","ENTER CODE","输入验证码","कोड दर्ज करें","INTRODUCIR CÓDIGO","أدخل الرمز","SAISIR LE CODE","কোড লিখুন","DIGITE O CÓDIGO","MASUKKAN KODE","کوڈ درج کریں"},
            new[]{"Логин","Username","用户名","यूज़रनेम","Usuario","اسم المستخدم","Identifiant","ব্যবহারকারীর নাম","Usuário","Nama pengguna","صارف نام"},
            new[]{"Пароль","Password","密码","पासवर्ड","Contraseña","كلمة المرور","Mot de passe","পাসওয়ার্ড","Senha","Kata sandi","پاس ورڈ"},
            new[]{"Электронная почта","Email","电子邮件","ईमेल","Correo electrónico","البريد الإلكتروني","E-mail","ইমেল","E-mail","Email","ای میل"},
            new[]{"Код подтверждения","Verification code","验证码","सत्यापन कोड","Código de verificación","رمز التحقق","Code de vérification","যাচাইকরণ কোড","Código de verificação","Kode verifikasi","تصدیقی کوڈ"},
            new[]{"Аккаунт","Account","账户","खाता","Cuenta","الحساب","Compte","অ্যাকাউন্ট","Conta","Akun","اکاؤنٹ"},
            new[]{"Сменить аккаунт","Switch account","切换账户","खाता बदलें","Cambiar cuenta","تبديل الحساب","Changer de compte","অ্যাকাউন্ট বদলান","Trocar de conta","Ganti akun","اکاؤنٹ تبدیل کریں"},
            new[]{"Сохранить","Save","保存","सहेजें","Guardar","حفظ","Enregistrer","সংরক্ষণ","Salvar","Simpan","محفوظ کریں"},
            new[]{"Редактировать","Edit","编辑","संपादित करें","Editar","تعديل","Modifier","সম্পাদনা","Editar","Edit","ترمیم"},
            new[]{"Отмена","Cancel","取消","रद्द करें","Cancelar","إلغاء","Annuler","বাতিল","Cancelar","Batal","منسوخ کریں"},
            new[]{"Подтвердить","Confirm","确认","पुष्टि करें","Confirmar","تأكيد","Confirmer","নিশ্চিত করুন","Confirmar","Konfirmasi","تصدیق کریں"},
            new[]{"Фамилия","Surname","姓氏","उपनाम","Apellido","اسم العائلة","Nom de famille","পদবি","Sobrenome","Nama keluarga","خاندانی نام"},
            new[]{"Имя","First name","名字","नाम","Nombre","الاسم","Prénom","নাম","Nome","Nama depan","پہلا نام"},
            new[]{"Отчество","Patronymic","父称","पितृनाम","Patronímico","اسم الأب","Patronyme","পিতৃনাম","Patronímico","Patronimik","والد کا نام"},
            new[]{"Телефон","Phone","电话","फ़ोन","Teléfono","الهاتف","Téléphone","ফোন","Telefone","Telepon","فون"},
            new[]{"Адрес","Address","地址","पता","Dirección","العنوان","Adresse","ঠিকানা","Endereço","Alamat","پتہ"},
            new[]{"Режим работы","Opening hours","营业时间","कार्य समय","Horario","ساعات العمل","Horaires d'ouverture","খোলার সময়","Horário de funcionamento","Jam buka","کھلنے کے اوقات"},
            new[]{"О ТРЕНИРОВОЧНОМ ЦЕНТРЕ","ABOUT THE TRAINING CENTRE","关于训练中心","प्रशिक्षण केंद्र के बारे में","SOBRE EL CENTRO","عن مركز التدريب","À PROPOS DU CENTRE","প্রশিক্ষণ কেন্দ্র সম্পর্কে","SOBRE O CENTRO","TENTANG PUSAT LATIHAN","تربیتی مرکز کے بارے میں"},
            new[]{"Назначение","Purpose","用途","उद्देश्य","Finalidad","الغرض","Objectif","উদ্দেশ্য","Finalidade","Tujuan","مقصد"},
            new[]{"НАПРАВЛЕНИЯ ПОДГОТОВКИ","TRAINING AREAS","训练项目","प्रशिक्षण के प्रकार","TIPOS DE ENTRENAMIENTO","مجالات التدريب","DOMAINES D'ENTRAÎNEMENT","প্রশিক্ষণের ধরন","ÁREAS DE TREINO","BIDANG LATIHAN","تربیتی شعبے"},
            new[]{"Владение клюшкой","Stickhandling","球杆控球","स्टिक नियंत्रण","Manejo del stick","التحكم بالعصا","Maniement du palet","স্টিক নিয়ন্ত্রণ","Controle do disco","Kontrol stik","اسٹک کنٹرول"},
            new[]{"Бросковая подготовка","Shooting practice","射门训练","शॉट अभ्यास","Entrenamiento de tiro","التدريب على التسديد","Entraînement au tir","শট অনুশীলন","Treino de arremesso","Latihan tembakan","شاٹ کی مشق"},
            new[]{"Хоккейная ОФП","Hockey fitness","冰球体能","हॉकी फिटनेस","Preparación física","اللياقة البدنية للهوكي","Préparation physique","শারীরিক প্রস্তুতি","Preparação física","Latihan fisik","جسمانی تیاری"},
            new[]{"Тренировки со специалистом","Coached training","教练指导训练","प्रशिक्षक के साथ अभ्यास","Entrenamiento con técnico","التدريب مع مدرب","Entraînement avec coach","প্রশিক্ষকের সঙ্গে অনুশীলন","Treino com técnico","Latihan dengan pelatih","کوچ کے ساتھ تربیت"},
            new[]{"ДОПОЛНИТЕЛЬНЫЕ УСЛУГИ","ADDITIONAL SERVICES","附加服务","अतिरिक्त सेवाएँ","SERVICIOS ADICIONALES","خدمات إضافية","SERVICES SUPPLÉMENTAIRES","অতিরিক্ত সেবা","SERVIÇOS ADICIONAIS","LAYANAN TAMBAHAN","اضافی خدمات"},
            new[]{"Свободное посещение","Open session","自由训练","खुला सत्र","Sesión libre","حصة مفتوحة","Séance libre","উন্মুক্ত সেশন","Sessão livre","Sesi bebas","آزاد سیشن"},
            new[]{"Дни рождения","Birthday parties","生日活动","जन्मदिन समारोह","Cumpleaños","حفلات أعياد الميلاد","Anniversaires","জন্মদিন অনুষ্ঠান","Festas de aniversário","Pesta ulang tahun","سالگرہ کی تقریبات"},
            new[]{"АРЕНДА В ПРИЛОЖЕНИИ","BOOKING IN THE APP","应用内预订","ऐप में बुकिंग","RESERVAS EN LA APP","الحجز في التطبيق","RÉSERVATION DANS L'APPLICATION","অ্যাপে বুকিং","RESERVA NO APLICATIVO","PEMESANAN DI APLIKASI","ایپ میں بکنگ"},
            new[]{"Тренировочные зоны","Training areas","训练区","प्रशिक्षण क्षेत्र","Zonas de entrenamiento","مناطق التدريب","Zones d'entraînement","প্রশিক্ষণ এলাকা","Áreas de treino","Area latihan","تربیتی علاقے"},
            new[]{"Стоимость и запись","Price and booking","价格及预约","मूल्य और बुकिंग","Precio y reserva","السعر والحجز","Prix et réservation","মূল্য ও বুকিং","Preço e reserva","Harga dan pemesanan","قیمت اور بکنگ"},
            new[]{"КОНТАКТЫ И РЕЖИМ РАБОТЫ","CONTACT AND OPENING HOURS","联系方式及营业时间","संपर्क और कार्य समय","CONTACTO Y HORARIO","الاتصال وساعات العمل","CONTACT ET HORAIRES","যোগাযোগ ও খোলার সময়","CONTATO E HORÁRIO","KONTAK DAN JAM BUKA","رابطہ اور اوقات"},
            new[]{"ИСТОЧНИКИ","SOURCES","来源","स्रोत","FUENTES","المصادر","SOURCES","উৎস","FONTES","SUMBER","ماخذ"},
            new[]{"ОФИЦИАЛЬНЫЙ САЙТ · О ЦЕНТРЕ","OFFICIAL WEBSITE · ABOUT","官方网站 · 关于中心","आधिकारिक वेबसाइट","SITIO OFICIAL · INFORMACIÓN","الموقع الرسمي","SITE OFFICIEL · CENTRE","অফিসিয়াল ওয়েবসাইট","SITE OFICIAL · CENTRO","SITUS RESMI · PUSAT","سرکاری ویب سائٹ"},
            new[]{"КОНТАКТЫ ЦЕНТРА","CENTRE CONTACTS","中心联系方式","केंद्र संपर्क","CONTACTO DEL CENTRO","بيانات الاتصال بالمركز","CONTACT DU CENTRE","কেন্দ্রের যোগাযোগ","CONTATO DO CENTRO","KONTAK PUSAT","مرکز کا رابطہ"},
            new[]{"ОТКРЫТЬ В ЯНДЕКС КАРТАХ","OPEN IN YANDEX MAPS","在 Yandex 地图中打开","Yandex Maps में खोलें","ABRIR EN YANDEX MAPS","فتح في خرائط ياندكس","OUVRIR DANS YANDEX MAPS","Yandex Maps খুলুন","ABRIR NO YANDEX MAPS","BUKA DI YANDEX MAPS","Yandex Maps میں کھولیں"},
            new[]{"Хоккейная школа","Hockey school","冰球学校","हॉकी स्कूल","Escuela de hockey","مدرسة الهوكي","École de hockey","হকি স্কুল","Escola de hóquei","Sekolah hoki","ہاکی اسکول"},
            new[]{"Игровой профиль","Player profile","球员资料","खिलाड़ी प्रोफ़ाइल","Perfil del jugador","ملف اللاعب","Profil du joueur","খেলোয়াড়ের প্রোফাইল","Perfil do jogador","Profil pemain","کھلاڑی کا پروفائل"},
            new[]{"Соревнования","Competitions","比赛","प्रतियोगिताएँ","Competiciones","المسابقات","Compétitions","প্রতিযোগিতা","Competições","Kompetisi","مقابلے"},
            new[]{"ДОСТИЖЕНИЯ И ДЕЯТЕЛЬНОСТЬ","ACHIEVEMENTS AND ACTIVITIES","成就与活动","उपलब्धियाँ और गतिविधियाँ","LOGROS Y ACTIVIDADES","الإنجازات والأنشطة","RÉALISATIONS ET ACTIVITÉS","অর্জন ও কার্যক্রম","CONQUISTAS E ATIVIDADES","PRESTASI DAN KEGIATAN","کامیابیاں اور سرگرمیاں"},
            new[]{"По сведениям автора","According to the author","据作者介绍","लेखक के अनुसार","Según el autor","وفقاً للمؤلف","Selon l'auteur","লেখকের মতে","Segundo o autor","Menurut penulis","مصنف کے مطابق"},
            new[]{"Девиз автора","Author's motto","作者座右铭","लेखक का आदर्श वाक्य","Lema del autor","شعار المؤلف","Devise de l'auteur","লেখকের মূলমন্ত্র","Lema do autor","Moto penulis","مصنف کا نصب العین"},
            new[]{"ФОТОГРАФИИ","PHOTOS","照片","तस्वीरें","FOTOS","الصور","PHOTOS","ছবি","FOTOS","FOTO","تصاویر"},
            new[]{"КОМАНДНЫЕ ФОТОГРАФИИ · САЛАВАТ ЮЛАЕВ 2008","TEAM PHOTOS · SALAVAT YULAEV 2008","团队照片 · 萨拉瓦特尤拉耶夫 2008","टीम तस्वीरें · सलावत युलायेव 2008","FOTOS DEL EQUIPO · SALAVAT YULAEV 2008","صور الفريق · سالافات يولايف 2008","PHOTOS D'ÉQUIPE · SALAVAT YULAEV 2008","দলের ছবি · সালাভাত ইউলায়েভ 2008","FOTOS DA EQUIPE · SALAVAT YULAEV 2008","FOTO TIM · SALAVAT YULAEV 2008","ٹیم کی تصاویر · سالاوات یولایف 2008"},
            new[]{"ОФИЦИАЛЬНЫЕ ИСТОЧНИКИ","OFFICIAL SOURCES","官方来源","आधिकारिक स्रोत","FUENTES OFICIALES","المصادر الرسمية","SOURCES OFFICIELLES","অফিসিয়াল উৎস","FONTES OFICIAIS","SUMBER RESMI","سرکاری ماخذ"},
            new[]{"Первенство ППФО","PPFO championship","PPFO 锦标赛","PPFO चैंपियनशिप","Campeonato PPFO","بطولة PPFO","Championnat PPFO","PPFO চ্যাম্পিয়নশিপ","Campeonato PPFO","Kejuaraan PPFO","PPFO چیمپئن شپ"},
            new[]{"Первенство УФО","UFO championship","UFO 锦标赛","UFO चैंपियनशिप","Campeonato UFO","بطولة UFO","Championnat UFO","UFO চ্যাম্পিয়নশিপ","Campeonato UFO","Kejuaraan UFO","UFO چیمپئن شپ"},
            new[]{"ИСТОРИЯ ЗАКАЗОВ","BOOKING HISTORY","预订历史","बुकिंग इतिहास","HISTORIAL DE RESERVAS","سجل الحجوزات","HISTORIQUE DES RÉSERVATIONS","বুকিং ইতিহাস","HISTÓRICO DE RESERVAS","RIWAYAT PESANAN","بکنگ کی تاریخ"},
            new[]{"Детали заказа","Order details","订单详情","ऑर्डर विवरण","Detalles de reserva","تفاصيل الحجز","Détails de réservation","বুকিং বিবরণ","Detalhes da reserva","Detail pesanan","بکنگ کی تفصیلات"},
            new[]{"Отменить заказ","Cancel booking","取消预订","बुकिंग रद्द करें","Cancelar reserva","إلغاء الحجز","Annuler la réservation","বুকিং বাতিল","Cancelar reserva","Batalkan pesanan","بکنگ منسوخ کریں"},
            new[]{"Подтвердить заказ","Confirm booking","确认订单","बुकिंग की पुष्टि करें","Confirmar reserva","تأكيد الحجز","Confirmer la réservation","বুকিং নিশ্চিত","Confirmar reserva","Konfirmasi pesanan","بکنگ کی تصدیق"},
            new[]{"Свернуть фильтры","Collapse filters","收起筛选","फ़िल्टर छिपाएँ","Ocultar filtros","طي عوامل التصفية","Réduire les filtres","ফিল্টার লুকান","Ocultar filtros","Sembunyikan filter","فلٹر چھپائیں"},
            new[]{"Показать фильтры","Show filters","显示筛选","फ़िल्टर दिखाएँ","Mostrar filtros","إظهار عوامل التصفية","Afficher les filtres","ফিল্টার দেখান","Mostrar filtros","Tampilkan filter","فلٹر دکھائیں"},
            new[]{"Добавить сортировку","Add sorting","添加排序","क्रम जोड़ें","Añadir orden","إضافة ترتيب","Ajouter un tri","সাজানোর মানদণ্ড যোগ করুন","Adicionar ordenação","Tambah pengurutan","ترتیب شامل کریں"},
            new[]{"Новый","New","新建","नया","Nueva","جديد","Nouveau","নতুন","Novo","Baru","نیا"},
            new[]{"Подтверждён","Confirmed","已确认","पुष्टि हुई","Confirmada","مؤكد","Confirmé","নিশ্চিত","Confirmado","Dikonfirmasi","تصدیق شدہ"},
            new[]{"Отменён","Cancelled","已取消","रद्द","Cancelada","ملغى","Annulé","বাতিল","Cancelado","Dibatalkan","منسوخ"},
            new[]{"Свободно","Available","可用","उपलब्ध","Disponible","متاح","Disponible","উপলব্ধ","Disponível","Tersedia","دستیاب"},
            new[]{"Бронь","Booked","已预订","बुक किया गया","Reservado","محجوز","Réservé","বুক করা","Reservado","Dipesan","بک شدہ"},
            new[]{"Прошло","Past","已结束","समाप्त","Pasado","انتهى","Terminé","শেষ","Encerrado","Selesai","ختم"},
            new[]{"Около 300 г за 1 конус (оценка)","Approx. 300 g per cone (estimated)","每个锥约 300 克（估计）","लगभग 300 ग्राम प्रति कोन (अनुमानित)","Aprox. 300 g por cono (estimado)","حوالي 300 غ لكل مخروط (تقديري)","Env. 300 g par cône (estimation)","প্রতি কোন প্রায় ৩০০ গ্রাম (আনুমানিক)","Aprox. 300 g por cone (estimativa)","Sekitar 300 g per kerucut (perkiraan)","تقریباً 300 گرام فی کون (تخمینہ)"},
            new[]{"Около 220 г за 1 конус (оценка)","Approx. 220 g per cone (estimated)","每个锥约 220 克（估计）","लगभग 220 ग्राम प्रति कोन (अनुमानित)","Aprox. 220 g por cono (estimado)","حوالي 220 غ لكل مخروط (تقديري)","Env. 220 g par cône (estimation)","প্রতি কোন প্রায় ২২০ গ্রাম (আনুমানিক)","Aprox. 220 g por cone (estimativa)","Sekitar 220 g per kerucut (perkiraan)","تقریباً 220 گرام فی کون (تخمینہ)"},
            new[]{"Около 140 г за 1 конус (оценка)","Approx. 140 g per cone (estimated)","每个锥约 140 克（估计）","लगभग 140 ग्राम प्रति कोन (अनुमानित)","Aprox. 140 g por cono (estimado)","حوالي 140 غ لكل مخروط (تقديري)","Env. 140 g par cône (estimation)","প্রতি কোন প্রায় ১৪০ গ্রাম (আনুমানিক)","Aprox. 140 g por cone (estimativa)","Sekitar 140 g per kerucut (perkiraan)","تقریباً 140 گرام فی کون (تخمینہ)"},
            new[]{"Плотный пластик","Rigid plastic","硬质塑料","मज़बूत प्लास्टिक","Plástico rígido","بلاستيك صلب","Plastique rigide","শক্ত প্লাস্টিক","Plástico rígido","Plastik kaku","سخت پلاسٹک"},
            new[]{"Зависит от модели","Depends on model","取决于型号","मॉडल पर निर्भर","Depende del modelo","حسب الطراز","Selon le modèle","মডেলের উপর নির্ভরশীল","Depende do modelo","Tergantung model","ماڈل پر منحصر"},
            new[]{"Весь указанный инвентарь предоставляется на одну тренировочную зону на протяжении всего 60-минутного сеанса.","All listed equipment is provided per training area for the entire 60-minute session.","所列器材按每个训练区提供，适用于整个60分钟训练。","सभी सूचीबद्ध उपकरण प्रत्येक प्रशिक्षण क्षेत्र में पूरे 60 मिनट के सत्र के लिए उपलब्ध हैं।","Todo el material indicado se facilita por zona durante la sesión de 60 minutos.","تتوفر جميع المعدات المذكورة لكل منطقة طوال الحصة البالغة 60 دقيقة.","Tout le matériel indiqué est fourni par zone pendant la séance de 60 minutes.","প্রতি প্রশিক্ষণ এলাকায় পুরো ৬০ মিনিটের সেশনের জন্য তালিকাভুক্ত সরঞ্জাম দেওয়া হয়।","Todo o equipamento listado é fornecido por área durante a sessão de 60 minutos.","Semua peralatan terdaftar disediakan per area selama sesi 60 menit.","درج تمام سامان ہر تربیتی علاقے میں 60 منٹ کے پورے سیشن کے لیے فراہم کیا جاتا ہے۔"},
            new[]{"За 24 часа и более — без удержания. Менее чем за 24 часа до начала — расчётное удержание 20% стоимости заказа (учебная версия). Фактическое удержание допускается только в пределах подтверждённых расходов по закону.","At least 24 hours before: no deduction. Less than 24 hours: estimated deduction of 20% (training version). Actual deductions are limited to documented expenses under the law.","提前至少24小时取消不扣款；不足24小时预计扣除20%（教学版本）。实际扣款依法限于有凭证的费用。","24 घंटे या अधिक पहले रद्द करने पर कटौती नहीं; 24 घंटे से कम पर अनुमानित 20% कटौती (शैक्षिक संस्करण)। वास्तविक कटौती कानून के अनुसार प्रमाणित खर्चों तक सीमित है।","Con 24 horas o más: sin retención. Con menos de 24 horas: retención estimada del 20 % (versión educativa). La retención real se limita a gastos justificados conforme a la ley.","قبل 24 ساعة أو أكثر: بلا اقتطاع. أقل من 24 ساعة: اقتطاع تقديري 20% (نسخة تعليمية). يقتصر الاقتطاع الفعلي قانوناً على النفقات المثبتة.","Au moins 24 h avant : aucune retenue. Moins de 24 h : retenue estimée de 20 % (version éducative). La retenue réelle est limitée aux dépenses justifiées par la loi.","২৪ ঘণ্টা বা বেশি আগে বাতিল করলে কাটতি নেই। ২৪ ঘণ্টার কম হলে আনুমানিক ২০% কাটতি (শিক্ষামূলক সংস্করণ)। প্রকৃত কাটতি আইন অনুযায়ী প্রমাণিত ব্যয়ের মধ্যে সীমিত।","Com 24 h ou mais: sem retenção. Com menos de 24 h: retenção estimada de 20% (versão educacional). A retenção real limita-se às despesas comprovadas por lei.","24 jam atau lebih: tanpa potongan. Kurang dari 24 jam: potongan perkiraan 20% (versi pendidikan). Potongan aktual dibatasi biaya yang dibuktikan sesuai hukum.","24 گھنٹے یا زیادہ پہلے منسوخی پر کوئی کٹوتی نہیں۔ 24 گھنٹے سے کم پر تخمینی 20% کٹوتی (تعلیمی ورژن)۔ اصل کٹوتی قانون کے مطابق ثابت شدہ اخراجات تک محدود ہے۔"}
        };
        private static readonly Dictionary<string,string[]> Map=Rows.Concat(ExtraRows).GroupBy(row=>row[0],StringComparer.OrdinalIgnoreCase).ToDictionary(group=>group.Key,group=>group.First(),StringComparer.OrdinalIgnoreCase);
        internal static string T(string text)
        {
            int index=Index;if(index==0||string.IsNullOrEmpty(text))return text;
            string normalized=text.Replace('\n',' ').Trim();
            if(Map.TryGetValue(normalized,out var row))return row[index];
            string suffix=normalized.EndsWith("›")?"  ›":"";
            if(suffix.Length>0&&Map.TryGetValue(normalized.TrimEnd('›',' '),out row))return row[index]+suffix;
            // Composite catalogue captions, quantities and dimensions.
            if(normalized.Contains(" · ")||normalized.Contains(" шт.")||System.Text.RegularExpressions.Regex.IsMatch(normalized,@"\d\s+(м²|м|см|минут)(?![\p{L}])"))
            {
                string result=text;
                foreach(var item in Rows.Concat(ExtraRows).OrderByDescending(r=>r[0].Length))
                    if(item[0].Length>1)result=result.Replace(item[0],item[index],StringComparison.OrdinalIgnoreCase);
                result=System.Text.RegularExpressions.Regex.Replace(result,@"(?<=\d)\s+(м²|м|см)(?![\p{L}\p{N}])",m=>" "+Map[m.Groups[1].Value][index]);
                return result;
            }
            return text;
        }
    }
}
