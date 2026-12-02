using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Npgsql;

namespace LP_PopovD_App
{
    internal sealed record SavedDeviceAccount(long Id,string Login)
    {
        public override string ToString()=>Login;
    }
    internal sealed record AccountDetails(long Id,string Login,string Email,string Role,DateTime RegisteredUtc);

    // A session is an opaque 256-bit bearer token, not a stored login/password.
    // PostgreSQL receives only SHA-256(token). Local storage is scoped to the
    // Windows user (DPAPI CurrentUser) and the configured database.
    internal sealed class DeviceAccountSessions
    {
        private sealed record Entry(long Id,string Login,byte[] Token);
        private sealed record Vault(Guid Device,List<Entry> Entries);
        private readonly string path,connection;
        private readonly byte[] entropy;
        private readonly SemaphoreSlim operations=new(1,1);
        private Vault vault;
        private const int MaxAccounts=32;
        internal string? Warning{get;private set;}
        internal DeviceAccountSessions()
        {
            string cs=Environment.GetEnvironmentVariable("HOCKEY_DB_CONNECTION")??"";
            string scope="unconfigured";
            try
            {
                if(!string.IsNullOrWhiteSpace(cs))
                {
                    var b=new NpgsqlConnectionStringBuilder(cs){Timeout=5,CommandTimeout=10};
                    scope=string.Join("|",b.Host,b.Port,b.Database,b.Username);
                    cs=b.ConnectionString;
                }
            }
            catch(ArgumentException){cs="";}
            connection=cs;
            entropy=SHA256.HashData(Encoding.UTF8.GetBytes("TerritoryHockey/device-sessions/v1/"+scope));
            path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "TerritoryHockey","sessions-"+Convert.ToHexString(entropy.AsSpan(0,12))+".dat");
            vault=Load();
        }
        internal IReadOnlyList<SavedDeviceAccount> Accounts=>vault.Entries.Select(x=>new SavedDeviceAccount(x.Id,x.Login)).ToArray();
        private Vault Load()
        {
            try
            {
                if(!File.Exists(path))return new(Guid.NewGuid(),new());
                if(new FileInfo(path).Length>128*1024)throw new InvalidDataException();
                byte[] raw=ProtectedData.Unprotect(File.ReadAllBytes(path),entropy,DataProtectionScope.CurrentUser);
                try
                {
                    var state=JsonSerializer.Deserialize<Vault>(raw);
                    if(state==null||state.Device==Guid.Empty||state.Entries==null||state.Entries.Count>MaxAccounts||
                        state.Entries.Any(e=>e==null||e.Id<=0||string.IsNullOrWhiteSpace(e.Login)||e.Login.Length>64||e.Token?.Length!=32)||
                        state.Entries.Select(e=>e.Id).Distinct().Count()!=state.Entries.Count)
                        throw new InvalidDataException();
                    return state;
                }
                finally{CryptographicOperations.ZeroMemory(raw);}
            }
            catch(Exception e) when(e is IOException or InvalidDataException or UnauthorizedAccessException or CryptographicException or JsonException)
            {
                Warning="Не удалось прочитать защищённые сессии. Войдите заново.";
                return new(Guid.NewGuid(),new());
            }
        }
        private void Save(Vault state)
        {
            string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            byte[] raw=JsonSerializer.SerializeToUtf8Bytes(state);
            try
            {
                byte[] encrypted=ProtectedData.Protect(raw,entropy,DataProtectionScope.CurrentUser);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllBytes(temp,encrypted);
                File.Move(temp,path,true);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(raw);
                try{File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }
        private async Task<NpgsqlConnection> OpenAsync()
        {
            if(string.IsNullOrWhiteSpace(connection))throw new InvalidOperationException("Подключение PostgreSQL не настроено.");
            var c=new NpgsqlConnection(connection);
            try{await c.OpenAsync();return c;}catch{await c.DisposeAsync();throw;}
        }
        private static NpgsqlCommand Command(NpgsqlConnection c,string sql,params (string Name,object Value)[] args)
        {
            var cmd=new NpgsqlCommand(sql,c);
            foreach(var (name,value) in args)cmd.Parameters.AddWithValue(name,value);
            return cmd;
        }
        private async Task RevokeRemoteAsync(Guid device,byte[] token)
        {
            await using var c=await OpenAsync();
            await using var cmd=Command(c,"SELECT public.hockey_revoke_device_session(@device,@digest)",
                ("device",device),("digest",SHA256.HashData(token)));
            await cmd.ExecuteNonQueryAsync();
        }

        // Called only after the normal password + OTP/registration flow completed.
        internal async Task RememberVerifiedAsync(HockeyActor actor)
        {
            await operations.WaitAsync();
            byte[] token=RandomNumberGenerator.GetBytes(32);
            bool issued=false,stored=false;
            try
            {
                if(vault.Entries.Count>=MaxAccounts&&!vault.Entries.Any(e=>e.Id==actor.Id))
                {Warning="На устройстве сохранено 32 аккаунта. Выйдите из одного из них.";return;}
                await using(var c=await OpenAsync())
                {
                    await using(var check=Command(c,"SELECT to_regprocedure('public.hockey_issue_device_session(bigint,uuid,bytea)') IS NOT NULL"))
                        if(await check.ExecuteScalarAsync() is not true)
                        {Warning="Для сохранения входа выполните Task19-Device_sessions.sql в PostgreSQL.";return;}
                    await using var cmd=Command(c,"SELECT public.hockey_issue_device_session(@account,@device,@digest)",
                        ("account",actor.Id),("device",vault.Device),("digest",SHA256.HashData(token)));
                    await cmd.ExecuteNonQueryAsync();
                }
                issued=true;
                var old=vault.Entries.FirstOrDefault(e=>e.Id==actor.Id);
                var next=new Vault(vault.Device,new[]{new Entry(actor.Id,actor.Login,token)}
                    .Concat(vault.Entries.Where(e=>e.Id!=actor.Id)).ToList());
                await Task.Run(()=>Save(next));
                vault=next;stored=true;Warning=null;
                if(old!=null)CryptographicOperations.ZeroMemory(old.Token);
            }
            catch(Exception error)
            {
                Warning=error is PostgresException {SqlState:"42883" or "42P01"}
                    ?"Для сохранения входа выполните Task19-Device_sessions.sql в PostgreSQL."
                    :"Не удалось сохранить вход на устройстве. Текущий вход выполнен.";
                if(issued&&!stored)
                    try{await RevokeRemoteAsync(vault.Device,token);}catch(Exception e){System.Diagnostics.Trace.WriteLine(e.GetType().Name);}
            }
            finally
            {
                if(!stored)CryptographicOperations.ZeroMemory(token);
                operations.Release();
            }
        }

        internal async Task<HockeyActor?> ResolveAsync(long accountId)
        {
            await operations.WaitAsync();
            try
            {
                var entry=vault.Entries.FirstOrDefault(x=>x.Id==accountId);
                if(entry==null)return null;
                HockeyActor? actor=null;
                await using(var c=await OpenAsync())
                await using(var cmd=Command(c,"SELECT * FROM public.hockey_resolve_device_session(@device,@digest)",
                    ("device",vault.Device),("digest",SHA256.HashData(entry.Token))))
                await using(var r=await cmd.ExecuteReaderAsync())
                {
                    if(await r.ReadAsync()&&r.GetInt64(0)==entry.Id)
                        actor=new(r.GetInt64(0),r.GetString(1),r.GetString(2),r.GetString(3),r.GetString(4),r.GetString(5),r.GetString(6));
                }
                if(actor!=null)return actor;
                // Invalid/revoked session is never accepted just because its login is stored.
                var next=new Vault(vault.Device,vault.Entries.Where(x=>x.Id!=accountId).ToList());
                try{await Task.Run(()=>Save(next));}catch(Exception e) when(e is IOException or UnauthorizedAccessException or CryptographicException)
                {Warning="Сессия недействительна; не удалось обновить локальный список.";}
                vault=next;CryptographicOperations.ZeroMemory(entry.Token);
                return null;
            }
            finally{operations.Release();}
        }

        internal async Task<string?> SignOutAsync(long accountId)
        {
            await operations.WaitAsync();
            try
            {
                var entry=vault.Entries.FirstOrDefault(x=>x.Id==accountId);
                if(entry==null)return null;
                var next=new Vault(vault.Device,vault.Entries.Where(x=>x.Id!=accountId).ToList());
                bool remote=false,local=false;
                try{await RevokeRemoteAsync(vault.Device,entry.Token);remote=true;}
                catch(Exception e){System.Diagnostics.Trace.WriteLine("Session revoke: "+e.GetType().Name);}
                try{await Task.Run(()=>Save(next));local=true;}
                catch(Exception e){System.Diagnostics.Trace.WriteLine("Session vault: "+e.GetType().Name);}
                if(!remote&&!local)throw new InvalidOperationException("Не удалось завершить сессию. Проверьте подключение и доступ к локальному хранилищу.");
                vault=next;CryptographicOperations.ZeroMemory(entry.Token);
                return !remote?"Вход на устройстве удалён. Серверное завершение сессии не подтверждено."
                    :!local?"Сессия завершена на сервере. Локальный список не удалось обновить.":null;
            }
            finally{operations.Release();}
        }
        internal async Task<AccountDetails> DetailsAsync(long id)
        {
            await using var c=await OpenAsync();
            await using var cmd=Command(c,"SELECT id_account,login,email,role,registered_utc FROM public.hockey_account WHERE id_account=@id",("id",id));
            await using var r=await cmd.ExecuteReaderAsync();
            if(!await r.ReadAsync())throw new InvalidOperationException("Учётная запись не найдена.");
            return new(r.GetInt64(0),r.GetString(1),r.GetString(2),r.GetString(3),r.GetDateTime(4));
        }
    }
}
