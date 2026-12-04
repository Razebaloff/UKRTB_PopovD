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
        private static readonly Dictionary<string,string[]> Map=Rows.GroupBy(row=>row[0],StringComparer.OrdinalIgnoreCase).ToDictionary(group=>group.Key,group=>group.First(),StringComparer.OrdinalIgnoreCase);
        internal static string T(string text)
        {
            int index=Index;if(index==0||string.IsNullOrEmpty(text))return text;
            string normalized=text.Replace('\n',' ').Trim();
            if(Map.TryGetValue(normalized,out var row))return row[index];
            string suffix=normalized.EndsWith("›")?"  ›":"";
            if(suffix.Length>0&&Map.TryGetValue(normalized.TrimEnd('›',' '),out row))return row[index]+suffix;
            // Composite catalogue captions, quantities and dimensions.
            if(normalized.Contains(" · ")||normalized.Contains(" шт.")||normalized.Contains(" м")||normalized.Contains(" минут"))
            {
                string result=text;
                foreach(var item in Rows.OrderByDescending(r=>r[0].Length))
                    if(item[0].Length>1)result=result.Replace(item[0],item[index],StringComparison.OrdinalIgnoreCase);
                result=result.Replace(" м²"," "+Map["м²"][index]).Replace(" м"," "+Map["м"][index]);
                return result;
            }
            return text;
        }
    }
}
