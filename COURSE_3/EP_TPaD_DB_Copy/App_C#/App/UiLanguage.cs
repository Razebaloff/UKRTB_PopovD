namespace LP_PopovD_App
{
    // Translation keys are separate from booking data and database values.
    internal static class UiLanguage
    {
        internal static readonly string[] Names={"Русский","English","简体中文","हिन्दी","Español","العربية"};
        private static readonly string PathName=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TerritoryHockey","language.txt");
        internal static int Index{get;private set;}=Load();
        private static int Load(){try{return int.TryParse(File.ReadAllText(PathName),out int value)?Math.Clamp(value,0,5):0;}catch{return 0;}}
        internal static void Select(int index)
        {
            Index=Math.Clamp(index,0,5);
            try{Directory.CreateDirectory(Path.GetDirectoryName(PathName)!);File.WriteAllText(PathName,Index.ToString());}catch(IOException){}catch(UnauthorizedAccessException){}
        }
        private static readonly string[][] Rows=
        {
            new[]{"ВОЙТИ","SIGN IN","登录","साइन इन","INICIAR SESIÓN","تسجيل الدخول"},
            new[]{"ЗАРЕГИСТРИРОВАТЬСЯ","REGISTER","注册","पंजीकरण","REGISTRARSE","إنشاء حساب"},
            new[]{"ЗАКАЗАТЬ АРЕНДУ","BOOK TRAINING","预订训练","प्रशिक्षण बुक करें","RESERVAR","حجز التدريب"},
            new[]{"ВСЕ ЗАКАЗЫ","ALL ORDERS","全部订单","सभी बुकिंग","TODAS LAS RESERVAS","كل الحجوزات"},
            new[]{"ПРОФИЛЬ","PROFILE","个人资料","प्रोफ़ाइल","PERFIL","الملف الشخصي"},
            new[]{"ИНФОРМАЦИЯ","INFORMATION","信息","जानकारी","INFORMACIÓN","المعلومات"},
            new[]{"РАСПИСАНИЕ ЗАНЯТИЙ","SCHEDULE","课程时间表","समय सारणी","HORARIO","الجدول"},
            new[]{"РАСПИСАНИЕ","SCHEDULE","时间表","समय सारणी","HORARIO","الجدول"},
            new[]{"МОИ ЗАКАЗЫ","MY BOOKINGS","我的预订","मेरी बुकिंग","MIS RESERVAS","حجوزاتي"},
            new[]{"УЧЁТНЫЕ ЗАПИСИ","ACCOUNTS","账户","खाते","CUENTAS","الحسابات"},
            new[]{"НАЗАД","BACK","返回","वापस","ATRÁS","رجوع"},
            new[]{"КО ВХОДУ","SIGN-IN SCREEN","返回登录","लॉगिन पर जाएँ","VOLVER AL ACCESO","العودة للدخول"},
            new[]{"ПРИСЛАТЬ КОД В SMS","SEND SMS CODE","发送短信验证码","SMS कोड भेजें","ENVIAR CÓDIGO SMS","إرسال رمز SMS"},
            new[]{"ПРИСЛАТЬ КОД НА ЭЛ. ПОЧТУ","SEND EMAIL CODE","发送邮件验证码","ईमेल कोड भेजें","ENVIAR CÓDIGO POR CORREO","إرسال رمز البريد"},
            new[]{"СОХРАНЁННЫЕ АККАУНТЫ","SAVED ACCOUNTS","已保存账户","सहेजे गए खाते","CUENTAS GUARDADAS","الحسابات المحفوظة"},
            new[]{"ДЕТАЛИ АРЕНДЫ","RENTAL DETAILS","租用详情","किराये का विवरण","DETALLES DE ALQUILER","تفاصيل الاستئجار"},
            new[]{"ВРЕМЯ И ТРЕНИРОВОЧНАЯ ЗОНА","TIME AND TRAINING AREA","时间与训练区","समय और प्रशिक्षण क्षेत्र","HORA Y ZONA DE ENTRENAMIENTO","الوقت ومنطقة التدريب"},
            new[]{"Дата","Date","日期","तारीख","Fecha","التاريخ"},
            new[]{"Сеанс","Session","场次","सत्र","Sesión","الحصة"},
            new[]{"Зона","Area","区域","क्षेत्र","Zona","المنطقة"},
            new[]{"Зона 1","Area 1","区域 1","क्षेत्र 1","Zona 1","المنطقة 1"},
            new[]{"Зона 2","Area 2","区域 2","क्षेत्र 2","Zona 2","المنطقة 2"},
            new[]{"Общая площадь","Total area","总面积","कुल क्षेत्रफल","Superficie total","المساحة الإجمالية"},
            new[]{"ПРАВИЛА","RULES","规则","नियम","NORMAS","القواعد"},
            new[]{"ПРАВИЛА АРЕНДЫ","RENTAL RULES","租用规则","किराये के नियम","NORMAS DE ALQUILER","قواعد الاستئجار"},
            new[]{"Отмена бронирования","Cancellation","取消预订","बुकिंग रद्द करना","Cancelación","إلغاء الحجز"},
            new[]{"Арендатор","Customer","租用人","ग्राहक","Cliente","المستأجر"},
            new[]{"Стоимость","Price","价格","मूल्य","Precio","السعر"},
            new[]{"Не указана","Not specified","未注明","निर्दिष्ट नहीं","No especificado","غير محدد"},
            new[]{"СПОРТИВНЫЙ ИНВЕНТАРЬ","SPORTS EQUIPMENT","运动器材","खेल उपकरण","MATERIAL DEPORTIVO","المعدات الرياضية"},
            new[]{"Комплект на одну тренировочную зону","Equipment per area","每个训练区的器材","प्रति क्षेत्र उपकरण","Material por zona","معدات كل منطقة"},
            new[]{"КОНУСЫ","CONES","训练锥","कोन","CONOS","الأقماع"},
            new[]{"ШАЙБЫ","PUCKS","冰球","पक","DISCOS","أقراص الهوكي"},
            new[]{"ШАРИКИ","BALLS","训练球","गेंदें","PELOTAS","الكرات"},
            new[]{"ВОРОТА","GOALS","球门","गोल","PORTERÍAS","المرمى"},
            new[]{"ИМИТАТОРЫ ВРАТАРЯ","GOALIE TARGETS","守门员靶","गोलकीपर लक्ष्य","DIANAS DE PORTERO","أهداف حارس المرمى"},
            new[]{"ДЕТСКИЕ","JUNIOR","儿童","बच्चों के लिए","INFANTILES","للأطفال"},
            new[]{"ВЗРОСЛЫЕ","SENIOR","成人","वयस्कों के लिए","ADULTOS","للبالغين"},
            new[]{"ПОДТВЕРДИТЬ БРОНЬ","CONFIRM BOOKING","确认预订","बुकिंग की पुष्टि","CONFIRMAR RESERVA","تأكيد الحجز"},
            new[]{"Количество","Quantity","数量","मात्रा","Cantidad","الكمية"},
            new[]{"Тип","Type","类型","प्रकार","Tipo","النوع"},
            new[]{"Материал","Material","材质","सामग्री","Material","المادة"},
            new[]{"Размеры","Dimensions","尺寸","आयाम","Dimensiones","الأبعاد"},
            new[]{"Масса","Weight","重量","वज़न","Peso","الوزن"},
            new[]{"Справочные данные","Reference data","参考资料","संदर्भ जानकारी","Datos de referencia","بيانات مرجعية"},
            new[]{"ОТКРЫТЬ ИСТОЧНИК","OPEN SOURCE","打开来源","स्रोत खोलें","ABRIR FUENTE","فتح المصدر"},
            new[]{"Конус","Cone","训练锥","कोन","Cono","مخروط"},
            new[]{"см","cm","厘米","सेमी","cm","سم"},
            new[]{"м","m","米","मी","m","م"},
            new[]{"м²","m²","平方米","मी²","m²","م²"},
            new[]{"масштабная иллюстрация","scale illustration","比例示意图","पैमाने का चित्र","ilustración a escala","رسم بمقياس"},
            new[]{"Схема в масштабе · вид сверху","Scale plan · top view","比例平面图 · 俯视","मापानुसार योजना · ऊपर से","Plano a escala · vista superior","مخطط بمقياس · منظر علوي"},
            new[]{"ТЕРРИТОРИЯ ХОККЕЯ","HOCKEY TERRITORY","冰球天地","हॉकी क्षेत्र","TERRITORIO HOCKEY","إقليم الهوكي"},
            new[]{"ОБ АВТОРЕ ПРИЛОЖЕНИЯ","ABOUT THE AUTHOR","关于作者","लेखक के बारे में","SOBRE EL AUTOR","عن المؤلف"},
            new[]{"ОБ АВТОРЕ","ABOUT THE AUTHOR","关于作者","लेखक के बारे में","SOBRE EL AUTOR","عن المؤلف"},
            new[]{"НАЗАД В ГЛАВНОЕ МЕНЮ","MAIN MENU","返回主菜单","मुख्य मेनू","MENÚ PRINCIPAL","القائمة الرئيسية"},
            new[]{"НАЗАД К ИНФОРМАЦИИ","BACK TO INFORMATION","返回信息","जानकारी पर वापस","VOLVER A INFORMACIÓN","العودة للمعلومات"},
            new[]{"Конусы высокие","Tall cones","高训练锥","ऊँचे कोन","Conos altos","أقماع طويلة"},
            new[]{"Конусы средние","Medium cones","中训练锥","मध्यम कोन","Conos medianos","أقماع متوسطة"},
            new[]{"Конусы низкие","Low cones","低训练锥","छोटे कोन","Conos bajos","أقماع قصيرة"},
            new[]{"Шайбы стандартные","Standard pucks","标准冰球","मानक पक","Discos estándar","أقراص قياسية"},
            new[]{"Шайбы тяжёлые","Heavy pucks","加重冰球","भारी पक","Discos pesados","أقراص ثقيلة"},
            new[]{"Шайбы лёгкие","Light pucks","轻量冰球","हल्के पक","Discos ligeros","أقراص خفيفة"},
            new[]{"Шарики для дриблинга","Stickhandling balls","控球训练球","स्टिक नियंत्रण गेंदें","Pelotas de manejo","كرات التحكم بالعصا"},
            new[]{"Ворота хоккейные","Hockey goals","冰球球门","हॉकी गोल","Porterías de hockey","مرمى الهوكي"},
            new[]{"Имитаторы вратаря","Goalie targets","守门员靶","गोलकीपर लक्ष्य","Dianas de portero","أهداف حارس المرمى"},
            new[]{"Детские","Junior","儿童","बच्चों के लिए","Infantiles","للأطفال"},
            new[]{"Взрослые","Senior","成人","वयस्कों के लिए","Adultos","للبالغين"},
            new[]{"Деревянные","Wooden","木制","लकड़ी","De madera","خشبية"},
            new[]{"Стальные","Steel","钢制","स्टील","De acero","فولاذية"},
            new[]{"Тренировочные","Training","训练用","प्रशिक्षण","Entrenamiento","تدريب"},
            new[]{"шт.","pcs","件","नग","uds.","قطعة"},
            new[]{"минут","minutes","分钟","मिनट","minutos","دقيقة"},
            new[]{"Фото-пример: ","Example photo: ","示例照片：","उदाहरण फोटो: ","Foto de ejemplo: ","صورة نموذجية: "}
        };
        private static readonly string[][] ExtraRows=
        {
            new[]{"ЗАПОМНИТЬ МЕНЯ","REMEMBER ME","记住我","मुझे याद रखें","RECORDARME","تذكرني"},
            new[]{"ВВЕДИТЕ ЛОГИН","ENTER USERNAME","输入用户名","यूज़रनेम दर्ज करें","INTRODUCIR USUARIO","أدخل اسم المستخدم"},
            new[]{"ВВЕДИТЕ ПАРОЛЬ","ENTER PASSWORD","输入密码","पासवर्ड दर्ज करें","INTRODUCIR CONTRASEÑA","أدخل كلمة المرور"},
            new[]{"ВВЕДИТЕ ЭЛЕКТРОННУЮ ПОЧТУ","ENTER EMAIL","输入电子邮箱","ईमेल दर्ज करें","INTRODUCIR CORREO","أدخل البريد الإلكتروني"},
            new[]{"ВВЕДИТЕ КОД","ENTER CODE","输入验证码","कोड दर्ज करें","INTRODUCIR CÓDIGO","أدخل الرمز"},
            new[]{"Логин","Username","用户名","यूज़रनेम","Usuario","اسم المستخدم"},
            new[]{"Пароль","Password","密码","पासवर्ड","Contraseña","كلمة المرور"},
            new[]{"Электронная почта","Email","电子邮件","ईमेल","Correo electrónico","البريد الإلكتروني"},
            new[]{"Код подтверждения","Verification code","验证码","सत्यापन कोड","Código de verificación","رمز التحقق"},
            new[]{"Аккаунт","Account","账户","खाता","Cuenta","الحساب"},
            new[]{"Сменить аккаунт","Switch account","切换账户","खाता बदलें","Cambiar cuenta","تبديل الحساب"},
            new[]{"Сохранить","Save","保存","सहेजें","Guardar","حفظ"},
            new[]{"Редактировать","Edit","编辑","संपादित करें","Editar","تعديل"},
            new[]{"Отмена","Cancel","取消","रद्द करें","Cancelar","إلغاء"},
            new[]{"Подтвердить","Confirm","确认","पुष्टि करें","Confirmar","تأكيد"},
            new[]{"Фамилия","Surname","姓氏","उपनाम","Apellido","اسم العائلة"},
            new[]{"Имя","First name","名字","नाम","Nombre","الاسم"},
            new[]{"Отчество","Patronymic","父称","पितृनाम","Patronímico","اسم الأب"},
            new[]{"Телефон","Phone","电话","फ़ोन","Teléfono","الهاتف"},
            new[]{"Адрес","Address","地址","पता","Dirección","العنوان"},
            new[]{"Режим работы","Opening hours","营业时间","कार्य समय","Horario","ساعات العمل"},
            new[]{"О ТРЕНИРОВОЧНОМ ЦЕНТРЕ","ABOUT THE TRAINING CENTRE","关于训练中心","प्रशिक्षण केंद्र के बारे में","SOBRE EL CENTRO","عن مركز التدريب"},
            new[]{"Назначение","Purpose","用途","उद्देश्य","Finalidad","الغرض"},
            new[]{"НАПРАВЛЕНИЯ ПОДГОТОВКИ","TRAINING AREAS","训练项目","प्रशिक्षण के प्रकार","TIPOS DE ENTRENAMIENTO","مجالات التدريب"},
            new[]{"Владение клюшкой","Stickhandling","球杆控球","स्टिक नियंत्रण","Manejo del stick","التحكم بالعصا"},
            new[]{"Бросковая подготовка","Shooting practice","射门训练","शॉट अभ्यास","Entrenamiento de tiro","التدريب على التسديد"},
            new[]{"Хоккейная ОФП","Hockey fitness","冰球体能","हॉकी फिटनेस","Preparación física","اللياقة البدنية للهوكي"},
            new[]{"Тренировки со специалистом","Coached training","教练指导训练","प्रशिक्षक के साथ अभ्यास","Entrenamiento con técnico","التدريب مع مدرب"},
            new[]{"ДОПОЛНИТЕЛЬНЫЕ УСЛУГИ","ADDITIONAL SERVICES","附加服务","अतिरिक्त सेवाएँ","SERVICIOS ADICIONALES","خدمات إضافية"},
            new[]{"Свободное посещение","Open session","自由训练","खुला सत्र","Sesión libre","حصة مفتوحة"},
            new[]{"Дни рождения","Birthday parties","生日活动","जन्मदिन समारोह","Cumpleaños","حفلات أعياد الميلاد"},
            new[]{"АРЕНДА В ПРИЛОЖЕНИИ","BOOKING IN THE APP","应用内预订","ऐप में बुकिंग","RESERVAS EN LA APP","الحجز في التطبيق"},
            new[]{"Тренировочные зоны","Training areas","训练区","प्रशिक्षण क्षेत्र","Zonas de entrenamiento","مناطق التدريب"},
            new[]{"Стоимость и запись","Price and booking","价格及预约","मूल्य और बुकिंग","Precio y reserva","السعر والحجز"},
            new[]{"КОНТАКТЫ И РЕЖИМ РАБОТЫ","CONTACT AND OPENING HOURS","联系方式及营业时间","संपर्क और कार्य समय","CONTACTO Y HORARIO","الاتصال وساعات العمل"},
            new[]{"ИСТОЧНИКИ","SOURCES","来源","स्रोत","FUENTES","المصادر"},
            new[]{"ОФИЦИАЛЬНЫЙ САЙТ · О ЦЕНТРЕ","OFFICIAL WEBSITE · ABOUT","官方网站 · 关于中心","आधिकारिक वेबसाइट","SITIO OFICIAL · INFORMACIÓN","الموقع الرسمي"},
            new[]{"КОНТАКТЫ ЦЕНТРА","CENTRE CONTACTS","中心联系方式","केंद्र संपर्क","CONTACTO DEL CENTRO","بيانات الاتصال بالمركز"},
            new[]{"ОТКРЫТЬ В ЯНДЕКС КАРТАХ","OPEN IN YANDEX MAPS","在 Yandex 地图中打开","Yandex Maps में खोलें","ABRIR EN YANDEX MAPS","فتح في خرائط ياندكس"},
            new[]{"Хоккейная школа","Hockey school","冰球学校","हॉकी स्कूल","Escuela de hockey","مدرسة الهوكي"},
            new[]{"Игровой профиль","Player profile","球员资料","खिलाड़ी प्रोफ़ाइल","Perfil del jugador","ملف اللاعب"},
            new[]{"Соревнования","Competitions","比赛","प्रतियोगिताएँ","Competiciones","المسابقات"},
            new[]{"ДОСТИЖЕНИЯ И ДЕЯТЕЛЬНОСТЬ","ACHIEVEMENTS AND ACTIVITIES","成就与活动","उपलब्धियाँ और गतिविधियाँ","LOGROS Y ACTIVIDADES","الإنجازات والأنشطة"},
            new[]{"По сведениям автора","According to the author","据作者介绍","लेखक के अनुसार","Según el autor","وفقاً للمؤلف"},
            new[]{"Девиз автора","Author's motto","作者座右铭","लेखक का आदर्श वाक्य","Lema del autor","شعار المؤلف"},
            new[]{"ФОТОГРАФИИ","PHOTOS","照片","तस्वीरें","FOTOS","الصور"},
            new[]{"КОМАНДНЫЕ ФОТОГРАФИИ · САЛАВАТ ЮЛАЕВ 2008","TEAM PHOTOS · SALAVAT YULAEV 2008","团队照片 · 萨拉瓦特尤拉耶夫 2008","टीम तस्वीरें · सलावत युलायेव 2008","FOTOS DEL EQUIPO · SALAVAT YULAEV 2008","صور الفريق · سالافات يولايف 2008"},
            new[]{"ОФИЦИАЛЬНЫЕ ИСТОЧНИКИ","OFFICIAL SOURCES","官方来源","आधिकारिक स्रोत","FUENTES OFICIALES","المصادر الرسمية"},
            new[]{"Первенство ППФО","PPFO championship","PPFO 锦标赛","PPFO चैंपियनशिप","Campeonato PPFO","بطولة PPFO"},
            new[]{"Первенство УФО","UFO championship","UFO 锦标赛","UFO चैंपियनशिप","Campeonato UFO","بطولة UFO"},
            new[]{"ИСТОРИЯ ЗАКАЗОВ","BOOKING HISTORY","预订历史","बुकिंग इतिहास","HISTORIAL DE RESERVAS","سجل الحجوزات"},
            new[]{"Детали заказа","Order details","订单详情","ऑर्डर विवरण","Detalles de reserva","تفاصيل الحجز"},
            new[]{"Отменить заказ","Cancel booking","取消预订","बुकिंग रद्द करें","Cancelar reserva","إلغاء الحجز"},
            new[]{"Подтвердить заказ","Confirm booking","确认订单","बुकिंग की पुष्टि करें","Confirmar reserva","تأكيد الحجز"},
            new[]{"Свернуть фильтры","Collapse filters","收起筛选","फ़िल्टर छिपाएँ","Ocultar filtros","طي عوامل التصفية"},
            new[]{"Показать фильтры","Show filters","显示筛选","फ़िल्टर दिखाएँ","Mostrar filtros","إظهار عوامل التصفية"},
            new[]{"Добавить сортировку","Add sorting","添加排序","क्रम जोड़ें","Añadir orden","إضافة ترتيب"},
            new[]{"Новый","New","新建","नया","Nueva","جديد"},
            new[]{"Подтверждён","Confirmed","已确认","पुष्टि हुई","Confirmada","مؤكد"},
            new[]{"Отменён","Cancelled","已取消","रद्द","Cancelada","ملغى"},
            new[]{"Свободно","Available","可用","उपलब्ध","Disponible","متاح"},
            new[]{"Бронь","Booked","已预订","बुक किया गया","Reservado","محجوز"},
            new[]{"Прошло","Past","已结束","समाप्त","Pasado","انتهى"},
            new[]{"Около 300 г за 1 конус (оценка)","Approx. 300 g per cone (estimated)","每个锥约 300 克（估计）","लगभग 300 ग्राम प्रति कोन (अनुमानित)","Aprox. 300 g por cono (estimado)","حوالي 300 غ لكل مخروط (تقديري)"},
            new[]{"Около 220 г за 1 конус (оценка)","Approx. 220 g per cone (estimated)","每个锥约 220 克（估计）","लगभग 220 ग्राम प्रति कोन (अनुमानित)","Aprox. 220 g por cono (estimado)","حوالي 220 غ لكل مخروط (تقديري)"},
            new[]{"Около 140 г за 1 конус (оценка)","Approx. 140 g per cone (estimated)","每个锥约 140 克（估计）","लगभग 140 ग्राम प्रति कोन (अनुमानित)","Aprox. 140 g por cono (estimado)","حوالي 140 غ لكل مخروط (تقديري)"},
            new[]{"Плотный пластик","Rigid plastic","硬质塑料","मज़बूत प्लास्टिक","Plástico rígido","بلاستيك صلب"},
            new[]{"Зависит от модели","Depends on model","取决于型号","मॉडल पर निर्भर","Depende del modelo","حسب الطراز"},
            new[]{"Весь указанный инвентарь предоставляется на одну тренировочную зону на протяжении всего 60-минутного сеанса.","All listed equipment is provided per training area for the entire 60-minute session.","所列器材按每个训练区提供，适用于整个60分钟训练。","सभी सूचीबद्ध उपकरण प्रत्येक प्रशिक्षण क्षेत्र में पूरे 60 मिनट के सत्र के लिए उपलब्ध हैं।","Todo el material indicado se facilita por zona durante la sesión de 60 minutos.","تتوفر جميع المعدات المذكورة لكل منطقة طوال الحصة البالغة 60 دقيقة."},
            new[]{"За 24 часа и более — без удержания. Менее чем за 24 часа до начала — расчётное удержание 20% стоимости заказа (учебная версия). Фактическое удержание допускается только в пределах подтверждённых расходов по закону.","At least 24 hours before: no deduction. Less than 24 hours: estimated deduction of 20% (training version). Actual deductions are limited to documented expenses under the law.","提前至少24小时取消不扣款；不足24小时预计扣除20%（教学版本）。实际扣款依法限于有凭证的费用。","24 घंटे या अधिक पहले रद्द करने पर कटौती नहीं; 24 घंटे से कम पर अनुमानित 20% कटौती (शैक्षिक संस्करण)। वास्तविक कटौती कानून के अनुसार प्रमाणित खर्चों तक सीमित है।","Con 24 horas o más: sin retención. Con menos de 24 horas: retención estimada del 20 % (versión educativa). La retención real se limita a gastos justificados conforme a la ley.","قبل 24 ساعة أو أكثر: بلا اقتطاع. أقل من 24 ساعة: اقتطاع تقديري 20% (نسخة تعليمية). يقتصر الاقتطاع الفعلي قانوناً على النفقات المثبتة."}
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
