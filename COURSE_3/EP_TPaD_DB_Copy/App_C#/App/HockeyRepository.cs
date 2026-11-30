using Npgsql;
using NpgsqlTypes;

namespace LP_PopovD_App
{
    internal sealed record HockeyActor(long Id, string Login, string Role, string Last, string First, string Middle, string Email);
    internal sealed record HockeyOrder(Guid Id, DateTime Date, int Slot, int Zones, string Tenant, string Status, decimal Price, string Login, long Owner);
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
            using var q=Cmd(c,"SELECT a.id_account,a.login,a.role,coalesce(h.last_name,''),coalesce(h.name,''),coalesce(h.middle_name,''),a.email FROM public.hockey_account a LEFT JOIN public.human h USING(id_human) WHERE lower(a.login)=lower(@login)",("login",login));
            using var r=q.ExecuteReader();
            if(!r.Read()) throw new InvalidOperationException("Учётная запись не найдена.");
            return new(r.GetInt64(0),r.GetString(1),r.GetString(2),r.GetString(3),r.GetString(4),r.GetString(5),r.GetString(6));
        }
        internal void Profile(string login,string last,string first,string middle)
        {
            var actor=Actor(login);
            using var c=Open();
            using var q=Cmd(c,"SELECT public.hockey_save_profile(@a,@l,@f,@m)",("a",actor.Id),("l",last),("f",first),("m",middle));
            q.ExecuteNonQuery();
        }
        internal IReadOnlyList<TrainingBooking> Schedule(DateTime monday,string? login)
        {
            long actor=string.IsNullOrWhiteSpace(login)?0:Actor(login).Id;
            using var c=Open();
            using var q=Cmd(c, """
                SELECT b.id_booking,b.booking_date,b.slot,sum(z.zone)::int,
                       CASE WHEN b.id_account=@actor THEN b.tenant ELSE 'Занято' END,b.created_utc
                FROM public.hockey_booking b JOIN public.hockey_booking_zone z USING(id_booking)
                WHERE z.active AND b.booking_date>=@from AND b.booking_date<@to
                GROUP BY b.id_booking
                """,("actor",actor),("from",DateOnly.FromDateTime(monday)),("to",DateOnly.FromDateTime(monday.AddDays(7))));
            using var r=q.ExecuteReader();
            var rows=new List<TrainingBooking>();
            while(r.Read()) rows.Add(new(r.GetGuid(0),r.GetFieldValue<DateOnly>(1).ToDateTime(TimeOnly.MinValue),r.GetInt32(2),r.GetInt32(3),r.GetString(4),r.GetDateTime(5)));
            return rows;
        }
        internal void Book(string login,DateTime date,int slot,int zones,string tenant)
        {
            var actor=Actor(login);
            using var c=Open();
            using var q=Cmd(c,"SELECT public.hockey_create_booking(@id,@a,@d,@s,@z,@t)",("id",Guid.NewGuid()),("a",actor.Id),("d",DateOnly.FromDateTime(date)),("s",slot),("z",zones),("t",tenant));
            q.ExecuteNonQuery();
        }
        internal IReadOnlyList<HockeyOrder> Orders(string login)
        {
            var actor=Actor(login);
            using var c=Open();
            using var q=Cmd(c, """
                SELECT b.id_booking,b.booking_date,b.slot,sum(z.zone)::int,b.tenant,b.status,sum(ro.price),a.login,b.id_account
                FROM public.hockey_booking b JOIN public.hockey_booking_zone z USING(id_booking)
                JOIN public.order_on_rent o USING(id_order_on_rent)
                JOIN public.reserve_on_order ro USING(id_reserve_on_order)
                JOIN public.hockey_account a ON a.id_account=b.id_account
                WHERE (@staff OR b.id_account=@a)
                GROUP BY b.id_booking,a.login ORDER BY b.booking_date,b.slot,b.id_booking
                """,("staff",actor.Role!="user"),("a",actor.Id));
            using var r=q.ExecuteReader();
            var rows=new List<HockeyOrder>();
            while(r.Read()) rows.Add(new(r.GetGuid(0),r.GetFieldValue<DateOnly>(1).ToDateTime(TimeOnly.MinValue),r.GetInt32(2),r.GetInt32(3),r.GetString(4),r.GetString(5),r.GetDecimal(6),r.GetString(7),r.GetInt64(8)));
            return rows;
        }
        internal void Change(string login,Guid id,string action,string? tenant=null,decimal? price=null)
        {
            var actor=Actor(login);
            using var c=Open();
            using var q=Cmd(c,"SELECT public.hockey_change_booking(@a,@id,@action,@tenant,@price)",("a",actor.Id),("id",id),("action",action));
            q.Parameters.Add("tenant",NpgsqlDbType.Text).Value=(object?)tenant??DBNull.Value;
            q.Parameters.Add("price",NpgsqlDbType.Numeric).Value=(object?)price??DBNull.Value;
            q.ExecuteNonQuery();
        }
        internal static string Error(Exception e) => e switch
        {
            PostgresException { SqlState: "P0001" } p => p.MessageText,
            PostgresException { SqlState: "23505" } => "Запись уже существует или зона занята.",
            PostgresException { SqlState: "23503" } => "Запись связана с другими данными.",
            PostgresException { SqlState: "23514" } => "Значение нарушает ограничения базы данных.",
            NpgsqlException => "Не удалось выполнить запрос PostgreSQL. Проверьте подключение и миграции.",
            InvalidOperationException => e.Message,
            _ => "Не удалось выполнить операцию. Проверьте настройки и повторите."
        };
    }
}
