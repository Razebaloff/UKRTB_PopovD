using Npgsql;
string? cs=Environment.GetEnvironmentVariable("HOCKEY_DB_CONNECTION");
if(string.IsNullOrWhiteSpace(cs))throw new InvalidOperationException("Set HOCKEY_DB_CONNECTION in the local environment.");
using var c=new NpgsqlConnection(cs);c.Open();
void Check(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("PASS: "+name);}
using(var role=new NpgsqlCommand("SELECT current_user='hockey_app'",c))
    Check((bool)role.ExecuteScalar()!,"Using application database login");
using(var tx=c.BeginTransaction())
{
    using(var readOnly=new NpgsqlCommand("SET TRANSACTION READ ONLY",c,tx))readOnly.ExecuteNonQuery();
    string probe="security-check-"+Guid.NewGuid().ToString("N")+"' OR '1'='1";
    using(var q=new NpgsqlCommand("SELECT @value::text",c,tx))
    {
        q.Parameters.AddWithValue("value",probe);
        Check((string)q.ExecuteScalar()! == probe,"Parameter preserved literally");
    }
    using(var q=new NpgsqlCommand("SELECT count(*) FROM public.hockey_account WHERE lower(login)=lower(@login)",c,tx))
    {
        q.Parameters.AddWithValue("login",probe);
        Check((long)q.ExecuteScalar()! == 0,"SQL-like login treated as literal");
    }
    using(var q=new NpgsqlCommand("SELECT NOT has_column_privilege(current_user,'public.hockey_account','role','UPDATE') AND NOT has_column_privilege(current_user,'public.hockey_account','role','INSERT') AND NOT has_function_privilege(current_user,'public.hockey_set_role(bigint,bigint,text)','EXECUTE')",c,tx))
        Check((bool)q.ExecuteScalar()!,"No application role escalation by direct grants");
    tx.Rollback();
}
Console.WriteLine("Security checks complete; no records changed.");
