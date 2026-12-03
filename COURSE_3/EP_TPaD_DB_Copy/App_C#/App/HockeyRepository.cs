using Npgsql;
using NpgsqlTypes;

namespace LP_PopovD_App
{
    internal sealed class HockeyRepository
    {
        private static NpgsqlConnection Open()
        {
            string? cs=Environment.GetEnvironmentVariable("HOCKEY_DB_CONNECTION");
            if(string.IsNullOrWhiteSpace(cs)) throw new InvalidOperationException("Укажите HOCKEY_DB_CONNECTION.");
            var builder=new NpgsqlConnectionStringBuilder(cs) { Timeout=5, CommandTimeout=10 };
            var c=new NpgsqlConnection(builder.ConnectionString);
            try { c.Open(); return c; } catch { c.Dispose(); throw; }
        }
        private static NpgsqlCommand Cmd(NpgsqlConnection c,string sql,params (string,object)[] args)
        {
            var cmd=new NpgsqlCommand(sql,c);
            foreach(var (name,value) in args) cmd.Parameters.AddWithValue(name,value);
            return cmd;
        }
        internal HockeyActor Actor(string? login)
        {
            if(string.IsNullOrWhiteSpace(login)) throw new InvalidOperationException("Войдите в систему.");
            using var c=Open();
            return Actor(c,login);
        }
        private static HockeyActor Actor(NpgsqlConnection c,string login)
        {
            using var q=Cmd(c,"SELECT a.id_account,a.login,a.role,coalesce(h.last_name,''),coalesce(h.name,''),coalesce(h.middle_name,''),a.email,coalesce(to_jsonb(a)->>'phone',''),(to_jsonb(a)->>'phone_verified_utc') IS NOT NULL,(to_jsonb(a)->>'email_verified_utc') IS NOT NULL FROM public.hockey_account a LEFT JOIN public.human h USING(id_human) WHERE lower(a.login)=lower(@login)",("login",login));
            using var r=q.ExecuteReader();
            if(!r.Read()) throw new InvalidOperationException("Учётная запись не найдена.");
            string role=r.GetString(2);
            if(role is not ("user" or "manager" or "administrator"))
                throw new InvalidOperationException("Недопустимая роль учётной записи. Обратитесь к системному администратору.");
            return new(r.GetInt64(0),r.GetString(1),role,r.GetString(3),r.GetString(4),r.GetString(5),r.GetString(6)){Phone=r.GetString(7),PhoneVerified=r.GetBoolean(8),EmailVerified=r.GetBoolean(9)};
        }
        internal void Profile(string login,string last,string first,string middle,string? expectedRole=null,string? phone=null)
        {
            last=last.Trim();first=first.Trim();middle=middle.Trim();
            if(last.Length is <1 or >100 || first.Length is <1 or >100 || middle.Length>100 ||
                new[]{last,first,middle}.Any(v=>v.Any(char.IsControl)))
                throw new InvalidOperationException("Введите фамилию и имя (до 100 символов); отчество — при наличии. Управляющие символы недопустимы.");
            using var c=Open();
            var actor=Actor(c,login);
            if(expectedRole!=null && actor.Role!=expectedRole)throw new InvalidOperationException("Роль изменилась. Войдите заново.");
            if(phone!=null)
            {
                using var migration=Cmd(c,"SELECT to_regprocedure('public.hockey_save_profile_contact(bigint,text,text,text,text,text)') IS NOT NULL");
                if(migration.ExecuteScalar() is not true)
                {
                    if(!string.IsNullOrWhiteSpace(phone))
                        throw new InvalidOperationException("Для сохранения телефона выполните Task21-Profile_contact.sql в PostgreSQL.");
                    // Existing database: name updates remain available without phone.
                    phone=null;
                }
            }
            using var q=phone==null
                ?Cmd(c,"SELECT public.hockey_save_profile(@a,@l,@f,@m)",("a",actor.Id),("l",last),("f",first),("m",middle))
                :Cmd(c,"SELECT public.hockey_save_profile_contact(@a,@l,@f,@m,@p,@role)",("a",actor.Id),("l",last),("f",first),("m",middle),
                    ("p",PhoneNumberRules.Normalize(phone)),("role",expectedRole??actor.Role));
            q.ExecuteNonQuery();
        }
        internal IReadOnlyList<TrainingBooking> Schedule(DateTime monday,string? login)
        {
            using var c=Open();
            long actor=string.IsNullOrWhiteSpace(login)?0:Actor(c,login).Id;
            using var q=Cmd(c, """
                SELECT b.id_booking,b.booking_date,b.slot,sum(z.zone)::int,
                       CASE WHEN b.id_account=@actor THEN b.tenant ELSE 'Бронь' END,b.created_utc,b.id_account=@actor
                FROM public.hockey_booking b JOIN public.hockey_booking_zone z USING(id_booking)
                WHERE z.active AND b.booking_date>=@from AND b.booking_date<@to AND z.booking_date>=@from AND z.booking_date<@to
                GROUP BY b.id_booking
                UNION ALL
                SELECT md5(d.day::text||':'||g.slot::text||':'||t.zone::text)::uuid,d.day::date,g.slot,t.zone::int,'Бронь',now(),false
                FROM generate_series(CAST(@from AS timestamp),CAST(@to AS timestamp)-interval '1 day',interval '1 day') d(day)
                CROSS JOIN generate_series(0,10) g(slot)
                CROSS JOIN public.hockey_zone_tariff t
                WHERE EXISTS(
                    SELECT 1 FROM public.order_on_rent o JOIN public.rent_session s USING(id_rent_session)
                    JOIN public.accept ac USING(id_accept)
                    WHERE s.id_service=t.id_service AND ac.condition<>'Отменён'
                    AND s.start_time<d.day+interval '8 hours'+g.slot*interval '70 minutes'+interval '60 minutes'
                    AND s.end_time>d.day+interval '8 hours'+g.slot*interval '70 minutes'
                    AND NOT EXISTS(SELECT 1 FROM public.hockey_booking_zone z WHERE z.id_order_on_rent=o.id_order_on_rent)
                )
                """,("actor",actor),("from",DateOnly.FromDateTime(monday)),("to",DateOnly.FromDateTime(monday.AddDays(7))));
            using var r=q.ExecuteReader();
            var rows=new List<TrainingBooking>();
            while(r.Read()) rows.Add(new(r.GetGuid(0),r.GetFieldValue<DateOnly>(1).ToDateTime(TimeOnly.MinValue),r.GetInt32(2),r.GetInt32(3),r.GetString(4),r.GetDateTime(5),r.GetBoolean(6)));
            return rows;
        }
        internal decimal Quote(int zones)
        {
            using var c=Open();
            using var q=Cmd(c,"SELECT coalesce(sum(price),0),count(*) FROM public.hockey_zone_tariff WHERE (@z & zone)<>0",("z",zones));
            using var r=q.ExecuteReader();r.Read();
            if(r.GetInt64(1)!=(zones==3?2:1))throw new InvalidOperationException("Тариф не настроен.");
            return r.GetDecimal(0);
        }
        internal IReadOnlyList<RoleAccount> Accounts(string login)
        {
            using var c=Open();
            var actor=Actor(c,login);
            if(actor.Role!="administrator")throw new InvalidOperationException("Нет прав администратора.");
            using var q=Cmd(c,"SELECT id_account,login,role FROM public.hockey_account ORDER BY login,id_account");
            using var r=q.ExecuteReader();var rows=new List<RoleAccount>();
            while(r.Read()) rows.Add(new(r.GetInt64(0),r.GetString(1),r.GetString(2)));
            return rows;
        }
        internal static string BookingTenant(HockeyActor actor)
        {
            string full=string.Join(" ",new[]{actor.Last,actor.First,actor.Middle}.Where(part=>!string.IsNullOrWhiteSpace(part)));
            // Legacy order display column is varchar(80); account ID remains authoritative.
            return full.Length<=80?full:full[..80].TrimEnd();
        }
        internal void Book(string login,DateTime date,int slot,int zones,string tenant)
        {
            using var c=Open();
            var actor=Actor(c,login);
            if(actor.Role!="user")throw new InvalidOperationException("Бронирование доступно только пользователю.");
            if(string.IsNullOrWhiteSpace(actor.Last)||string.IsNullOrWhiteSpace(actor.First))throw new InvalidOperationException("Заполните профиль владельца.");
            tenant=BookingTenant(actor);
            if(slot<0||slot>=TrainingSchedule.Slots.Count||zones is <1 or >3||string.IsNullOrWhiteSpace(tenant)||tenant.Trim().Length>80||tenant.Any(char.IsControl))
                throw new InvalidOperationException("Проверьте время, зоны и арендатора.");
            var start=date.Date.Add(TrainingSchedule.Slots[slot].Start.ToTimeSpan());
            if(start<=TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow,"Ekaterinburg Standard Time"))throw new InvalidOperationException("Сеанс уже начался.");
            using var q=Cmd(c,"SELECT public.hockey_create_booking(@id,@a,@d,@s,@z,@t)",("id",Guid.NewGuid()),("a",actor.Id),("d",DateOnly.FromDateTime(date)),("s",slot),("z",zones),("t",tenant.Trim()));
            q.ExecuteNonQuery();
        }
        internal IReadOnlyList<HockeyOrder> Orders(string login, bool ownOnly=false)
        {
            return OrderSnapshot(login,ownOnly).Orders;
        }
        internal (HockeyActor Actor,IReadOnlyList<HockeyOrder> Orders) OrderSnapshot(string login,bool ownOnly=false,Guid? selected=null)
        {
            using var c=Open();
            var actor=Actor(c,login);
            // Фильтр владельца применяется до агрегации; отдельные статические запросы вместо OR.
            const string select="SELECT o.id_booking,o.booking_date,o.slot,o.zones,o.tenant,o.status,o.price,a.login,o.id_account,coalesce(to_jsonb(a)->>'phone',''),a.email,coalesce((to_jsonb(b)->>'cancellation_fee')::numeric,0) FROM public.hockey_order_report o JOIN public.hockey_account a ON a.id_account=o.id_account JOIN public.hockey_booking b ON b.id_booking=o.id_booking";
            const string order=" ORDER BY o.booking_date,o.slot,o.id_booking";
            bool staff=!ownOnly && (actor.Role is "manager" or "administrator");
            // Только константные фрагменты SQL; ID передаётся параметром.
            string where=staff?(selected.HasValue?" WHERE o.id_booking=@id":""):
                (selected.HasValue?" WHERE o.id_account=@a AND o.id_booking=@id":" WHERE o.id_account=@a");
            using var q=Cmd(c,select+where+order);
            if(!staff)q.Parameters.AddWithValue("a",actor.Id);
            if(selected.HasValue)q.Parameters.AddWithValue("id",selected.Value);
            using var r=q.ExecuteReader();
            var rows=new List<HockeyOrder>();
            while(r.Read()) rows.Add(new(r.GetGuid(0),r.GetFieldValue<DateOnly>(1).ToDateTime(TimeOnly.MinValue),r.GetInt32(2),r.GetInt32(3),r.GetString(4),r.GetString(5),r.GetDecimal(6),r.GetString(7),r.GetInt64(8)){Phone=r.GetString(9),Email=r.GetString(10),CancellationFee=r.GetDecimal(11)});
            return (actor,rows);
        }
        internal void Change(string login,Guid id,string action,string? tenant=null,decimal? price=null)
        {
            using var c=Open();
            var actor=Actor(c,login);
            if((actor.Role=="user"&&(action!="cancel" || price.HasValue)) ||
               (actor.Role=="manager"&&(action is not ("confirm" or "cancel") || price.HasValue)) ||
               (actor.Role=="administrator"&&action is not ("edit" or "cancel" or "delete")))
                throw new InvalidOperationException("Недостаточно прав для операции.");
            if(action=="edit"&&tenant!=null)throw new InvalidOperationException("Арендатор не изменяется.");
            if(action=="edit"&&!price.HasValue)return;
            if(price.HasValue&&(price.Value<0||price.Value>9999999999.99m||decimal.Round(price.Value,2)!=price.Value))throw new InvalidOperationException("Цена должна быть неотрицательной и содержать не более двух знаков после запятой.");
            if(action=="cancel"&&actor.Role=="user")
            {
                using var check=Cmd(c,"SELECT EXISTS(SELECT 1 FROM information_schema.columns WHERE table_schema='public' AND table_name='hockey_booking' AND column_name='cancellation_fee')");
                if(check.ExecuteScalar() is not true)throw new InvalidOperationException("Выполните Task29-Cancellation_fee.sql.");
            }
            using var q=Cmd(c,"SELECT public.hockey_change_booking(@a,@id,@action,@tenant,@price)",("a",actor.Id),("id",id),("action",action));
            q.Parameters.Add("tenant",NpgsqlDbType.Text).Value=(object?)tenant??DBNull.Value;
            q.Parameters.Add("price",NpgsqlDbType.Numeric).Value=(object?)price??DBNull.Value;
            q.ExecuteNonQuery();
        }
        internal static string Error(Exception e) => e switch
        {
            PostgresException { SqlState: "P0001" } p => p.MessageText,
            PostgresException { SqlState: "23505", ConstraintName: "hockey_booking_zone_active_uq" } => "Выбранная зона уже занята. Обновите расписание и выберите другое время.",
            PostgresException { SqlState: "23505", ConstraintName: "hockey_account_login_uq" or "hockey_account_email_uq" } => "Логин или электронная почта уже зарегистрированы. Выберите другие данные.",
            PostgresException { SqlState: "23505" } => "Такая запись уже существует. Обновите данные и повторите операцию.",
            PostgresException { SqlState: "23503" } => "Связанная запись отсутствует или используется другими данными. Обновите список.",
            PostgresException { SqlState: "23502" } => "Не заполнено обязательное поле. Проверьте введённые данные.",
            PostgresException { SqlState: "23514" or "22001" or "22003" or "22P02" or "22007" or "22008" } => "Недопустимое значение. Проверьте формат, длину и диапазон введённых данных.",
            PostgresException { SqlState: "42501" } => "Недостаточно прав для операции. Обратитесь к системному администратору.",
            PostgresException { SqlState: "40001" or "40P01" or "55P03" } => "Данные одновременно изменяются. Обновите список и повторите операцию.",
            PostgresException { SqlState: "57014" } => "Время выполнения запроса истекло. Повторите операцию.",
            PostgresException { SqlState: "28P01" or "28000" } => "Не удалось авторизовать подключение к базе данных. Обратитесь к системному администратору.",
            PostgresException { SqlState: "42P01" or "42883" or "42703" } p => "Структура базы данных не соответствует версии приложения. Проверьте миграции PostgreSQL (SQLSTATE "+p.SqlState+").",
            PostgresException { SqlState: "3D000" } => "База данных недоступна или не существует. Обратитесь к системному администратору.",
            PostgresException => "База данных отклонила операцию. Обновите данные или обратитесь к системному администратору.",
            NpgsqlException { InnerException: TimeoutException } => "База данных не ответила вовремя. Повторите попытку.",
            NpgsqlException => "Нет связи с базой данных. Проверьте запуск PostgreSQL и повторите попытку.",
            UnauthorizedAccessException => "Нет доступа к выбранному файлу или папке. Выберите другое место сохранения.",
            IOException => "Не удалось записать или прочитать файл. Закройте его в другой программе и проверьте свободное место.",
            TimeoutException => "Время ожидания истекло. Повторите попытку.",
            InvalidOperationException => e.Message,
            _ => "Не удалось выполнить операцию. Повторите попытку или обратитесь к системному администратору."
        };
    }
}
