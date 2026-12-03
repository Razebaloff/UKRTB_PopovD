using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Npgsql;

namespace LP_PopovD_App
{
    internal sealed record SavedDeviceAccount(long Id,string Login)
    {
        internal string Role {get;init;}="";
        public override string ToString()=>Login;
    }
    internal sealed record AccountDetails(long Id,string Login,string Email,string Role,DateTime RegisteredUtc);
    internal sealed record PasswordRecoveryContacts(string Email,string VerifiedPhone);

    // A session is an opaque 256-bit bearer token, not a stored login/password.
    // PostgreSQL receives only SHA-256(token). Local storage is scoped to the
    // Windows user (DPAPI CurrentUser) and the configured database.
    internal sealed class DeviceAccountSessions
    {
        private sealed record Entry(long Id,string Login,byte[] Token)
        {
            public string Role{get;init;}="";
        }
        // V1 stored accounts in insertion order, but had no active account.
        // V2 distinguishes normal shutdown from an explicit sign-out.
        private sealed record Vault(Guid Device,List<Entry> Entries,long? ActiveAccountId=null,int Version=1);
        private const int CurrentVersion=2;
        private readonly string path,connection;
        private readonly byte[] entropy;
        private readonly SemaphoreSlim operations=new(1,1);
        private Vault vault;
        private bool needsUpgrade;
        private const int MaxAccounts=32;
        internal string? Warning{get;private set;}
        internal DeviceAccountSessions():this(null,null) { }

        // Separate path and connection are also used by isolated persistence tests.
        internal DeviceAccountSessions(string? filePath,string? connectionString)
        {
            string cs=connectionString??Environment.GetEnvironmentVariable("HOCKEY_DB_CONNECTION")??"";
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
            path=filePath??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "TerritoryHockey","sessions-"+Convert.ToHexString(entropy.AsSpan(0,12))+".dat");
            vault=Load();
        }
        internal IReadOnlyList<SavedDeviceAccount> Accounts=>vault.Entries.Select(x=>new SavedDeviceAccount(x.Id,x.Login){Role=x.Role}).ToArray();
        internal long? ActiveAccountId=>vault.ActiveAccountId;
        private static Vault Empty()=>new(Guid.NewGuid(),new(),null,CurrentVersion);
        private static bool ValidRole(string role)=>role is "user" or "manager" or "administrator";

        private static string FailureMessage(Exception error,string action)=>error switch
        {
            PostgresException {SqlState:"42883" or "42P01"}=>"Выполните Task19-Device_sessions.sql в PostgreSQL.",
            PostgresException {SqlState:"42501"}=>"Недостаточно прав для сессий (SQLSTATE 42501). Проверьте права hockey_runtime и Task19.",
            PostgresException p=>action+" PostgreSQL (SQLSTATE "+p.SqlState+").",
            NpgsqlException=>action+" Проверьте подключение к PostgreSQL.",
            CryptographicException=>action+" Windows не удалось обработать защищённое хранилище DPAPI.",
            IOException or UnauthorizedAccessException=>action+" Проверьте доступ к папке %LOCALAPPDATA%\\TerritoryHockey.",
            _=>action+" Повторите вход или обратитесь к администратору."
        };
        private Vault Load()
        {
            try
            {
                if(!File.Exists(path))return Empty();
                if(new FileInfo(path).Length>128*1024)throw new InvalidDataException();
                byte[] raw=ProtectedData.Unprotect(File.ReadAllBytes(path),entropy,DataProtectionScope.CurrentUser);
                try
                {
                    var state=JsonSerializer.Deserialize<Vault>(raw);
                    if(state==null||state.Device==Guid.Empty||state.Entries==null||state.Entries.Count>MaxAccounts||
                        state.Entries.Any(e=>e==null||e.Id<=0||string.IsNullOrWhiteSpace(e.Login)||e.Login.Length>64||e.Token?.Length!=32)||
                        state.Entries.Select(e=>e.Id).Distinct().Count()!=state.Entries.Count||
                        state.Version<0||state.Version>CurrentVersion)
                        throw new InvalidDataException();
                    // Missing version in old JSON may deserialize to 0 or the default 1.
                    needsUpgrade=state.Version<CurrentVersion;
                    long? active=needsUpgrade?state.Entries.FirstOrDefault()?.Id:state.ActiveAccountId;
                    if(active.HasValue&&!state.Entries.Any(e=>e.Id==active.Value))active=null;
                    return state with{ActiveAccountId=active,Version=CurrentVersion};
                }
                finally{CryptographicOperations.ZeroMemory(raw);}
            }
            catch(Exception e) when(e is IOException or InvalidDataException or UnauthorizedAccessException or CryptographicException or JsonException)
            {
                Warning="Не удалось прочитать защищённые сессии. Войдите заново.";
                return Empty();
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
                // Flush to disk before replacing the old vault. The previous
                // complete file remains available if writing the temporary file fails.
                using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {
                    stream.Write(encrypted);stream.Flush(flushToDisk:true);
                }
                File.Move(temp,path,true);
                needsUpgrade=false;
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
                var next=new Vault(vault.Device,new[]{new Entry(actor.Id,actor.Login,token){Role=actor.Role}}
                    .Concat(vault.Entries.Where(e=>e.Id!=actor.Id)).ToList(),actor.Id,CurrentVersion);
                await Task.Run(()=>Save(next));
                vault=next;stored=true;Warning=null;
                if(old!=null)CryptographicOperations.ZeroMemory(old.Token);
            }
            catch(Exception error)
            {
                Warning=FailureMessage(error,"Не удалось сохранить вход на устройстве.")+" Текущий вход выполнен.";
                System.Diagnostics.Trace.WriteLine("Device session save: "+error.GetType().Name+
                    (error is PostgresException pg?" SQLSTATE "+pg.SqlState:""));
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
                if(actor!=null)
                {
                    if(!ValidRole(actor.Role))throw new InvalidOperationException("Недопустимая роль учётной записи.");
                    if(entry.Role!=actor.Role||entry.Login!=actor.Login)
                    {
                        var updated=vault with{Entries=vault.Entries.Select(e=>e.Id==entry.Id?e with{Role=actor.Role,Login=actor.Login}:e).ToList()};
                        try{await Task.Run(()=>Save(updated));}catch(Exception error) when(error is IOException or UnauthorizedAccessException or CryptographicException)
                        {Warning="Не удалось обновить локальные данные аккаунта.";}
                        vault=updated;
                    }
                    return actor;
                }
                // Invalid/revoked session is never accepted just because its login is stored.
                var next=vault with{Entries=vault.Entries.Where(x=>x.Id!=accountId).ToList(),
                    ActiveAccountId=vault.ActiveAccountId==accountId?null:vault.ActiveAccountId};
                try{await Task.Run(()=>Save(next));}catch(Exception e) when(e is IOException or UnauthorizedAccessException or CryptographicException)
                {Warning="Сессия недействительна; не удалось обновить локальный список.";}
                vault=next;CryptographicOperations.ZeroMemory(entry.Token);
                return null;
            }
            finally{operations.Release();}
        }

        // Call only after ResolveAsync returned the selected account.
        // Persist before the main menu is opened so Stop Debugging does not lose selection.
        internal async Task<bool> SetActiveAsync(long accountId)
        {
            await operations.WaitAsync();
            try
            {
                var entry=vault.Entries.FirstOrDefault(e=>e.Id==accountId);
                if(entry==null)return false;
                if(vault.ActiveAccountId==accountId&&!needsUpgrade){Warning=null;return true;}
                var next=vault with{ActiveAccountId=accountId,Version=CurrentVersion,
                    Entries=new[]{entry}.Concat(vault.Entries.Where(e=>e.Id!=accountId)).ToList()};
                try
                {
                    await Task.Run(()=>Save(next));vault=next;Warning=null;return true;
                }
                catch(Exception error) when(error is IOException or UnauthorizedAccessException or CryptographicException)
                {
                    Warning=FailureMessage(error,"Не удалось сохранить выбранный аккаунт.");
                    return false;
                }
            }
            finally{operations.Release();}
        }

        internal async Task<HockeyActor?> RestoreActiveAsync()
        {
            long? id=ActiveAccountId;
            if(id==null)return null;
            try
            {
                var actor=await ResolveAsync(id.Value);
                if(actor==null)
                {
                    Warning="Предыдущая сессия завершена. Выберите сохранённый аккаунт или войдите заново.";
                    return null;
                }
                if((actor.Role is "manager" or "administrator")&&
                    (string.IsNullOrWhiteSpace(actor.Last)||string.IsNullOrWhiteSpace(actor.First)))
                {
                    Warning="Служебный профиль не заполнен. Выполните обычный вход.";
                    return null;
                }
                // V1 migration is persisted only after server-side validation.
                await SetActiveAsync(actor.Id);
                return actor;
            }
            catch(Exception error)
            {
                // A network or permission failure is not proof of revocation.
                // Keep all saved accounts and permit a manual retry later.
                Warning=FailureMessage(error,"Не удалось восстановить вход.");
                System.Diagnostics.Trace.WriteLine("Device session restore: "+error.GetType().Name+
                    (error is PostgresException pg?" SQLSTATE "+pg.SqlState:""));
                return null;
            }
        }

        // Returning to the entry screen is not a logout. Keep every token,
        // but do not automatically restore an account the user just left.
        internal async Task DeactivateAsync()
        {
            await operations.WaitAsync();
            try
            {
                if(vault.ActiveAccountId==null&&!needsUpgrade)return;
                var next=vault with{ActiveAccountId=null,Version=CurrentVersion};
                await Task.Run(()=>Save(next));
                vault=next;Warning=null;
            }
            finally{operations.Release();}
        }

        // Explicit session termination is a separate action in the account selector.
        internal async Task<string?> SignOutAsync(long accountId)
        {
            await operations.WaitAsync();
            try
            {
                var entry=vault.Entries.FirstOrDefault(x=>x.Id==accountId);
                var next=vault with{Entries=vault.Entries.Where(x=>x.Id!=accountId).ToList(),
                    ActiveAccountId=vault.ActiveAccountId==accountId?null:vault.ActiveAccountId,Version=CurrentVersion};
                if(entry==null)return null;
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
        internal bool HasSavedSession(long id)=>vault.Entries.Any(e=>e.Id==id);
        internal async Task RefreshAccountRolesAsync()
        {
            foreach(long id in vault.Entries.Where(e=>!ValidRole(e.Role)).Select(e=>e.Id).ToArray())
            {
                try{await ResolveAsync(id);}
                catch(Exception error){Warning=FailureMessage(error,"Не удалось обновить роль сохранённого аккаунта.");break;}
            }
        }

        internal async Task UpdateAccountAsync(long id,HockeyActor old,string login,string email,string phone)
        {
            await operations.WaitAsync();
            try
            {
                var entry=vault.Entries.FirstOrDefault(e=>e.Id==id)
                    ??throw new InvalidOperationException("Сессия завершена. Войдите заново.");
                await using(var c=await OpenAsync())
                {
                    await using(var check=Command(c,"SELECT to_regprocedure('public.hockey_update_account_contact(bigint,uuid,bytea,text,text,text,text,text,text)') IS NOT NULL"))
                        if(await check.ExecuteScalarAsync() is not true)
                            throw new InvalidOperationException("Выполните Task26-Account_edit.sql в PostgreSQL.");
                    await using var cmd=Command(c,"SELECT public.hockey_update_account_contact(@id,@device,@digest,@oldlogin,@oldemail,@oldphone,@login,@email,@phone)",
                        ("id",id),("device",vault.Device),("digest",SHA256.HashData(entry.Token)),
                        ("oldlogin",old.Login),("oldemail",old.Email),("oldphone",old.Phone),("login",login),("email",email),("phone",phone));
                    await cmd.ExecuteNonQueryAsync();
                }
                var next=vault with{Entries=vault.Entries.Select(e=>e.Id==id?e with{Login=login,Role=old.Role}:e).ToList()};
                try{await Task.Run(()=>Save(next));Warning=null;}
                catch(Exception error) when(error is IOException or UnauthorizedAccessException or CryptographicException)
                {Warning="Аккаунт сохранён, локальный список обновится при новом входе.";}
                vault=next;
            }
            finally{operations.Release();}
        }

        internal async Task MarkContactVerifiedAsync(long accountId,string channel,string contact)
        {
            await operations.WaitAsync();
            try
            {
                var entry=vault.Entries.FirstOrDefault(e=>e.Id==accountId)
                    ??throw new InvalidOperationException("Сессия завершена. Войдите заново.");
                await using var c=await OpenAsync();
                await using(var check=Command(c,"SELECT to_regprocedure('public.hockey_mark_contact_verified(bigint,uuid,bytea,text,text)') IS NOT NULL"))
                    if(await check.ExecuteScalarAsync() is not true)
                        throw new InvalidOperationException("Выполните Task27-Verified_contacts_and_orders.sql в PostgreSQL.");
                await using var cmd=Command(c,"SELECT public.hockey_mark_contact_verified(@id,@device,@digest,@channel,@contact)",
                    ("id",accountId),("device",vault.Device),("digest",SHA256.HashData(entry.Token)),("channel",channel),("contact",contact));
                await cmd.ExecuteNonQueryAsync();
            }
            finally{operations.Release();}
        }
        internal async Task<PasswordRecoveryContacts> RecoveryContactsAsync(long accountId)
        {
            await operations.WaitAsync();
            try
            {
                var entry=vault.Entries.FirstOrDefault(e=>e.Id==accountId)
                    ??throw new InvalidOperationException("Для смены пароля войдите заново.");
                await using var c=await OpenAsync();
                await using(var check=Command(c,"SELECT to_regprocedure('public.hockey_password_contacts(bigint,uuid,bytea)') IS NOT NULL"))
                    if(await check.ExecuteScalarAsync() is not true)
                        throw new InvalidOperationException("Выполните Task24-Password_change.sql в PostgreSQL.");
                await using var cmd=Command(c,"SELECT * FROM public.hockey_password_contacts(@account,@device,@digest)",
                    ("account",accountId),("device",vault.Device),("digest",SHA256.HashData(entry.Token)));
                await using var r=await cmd.ExecuteReaderAsync();
                if(!await r.ReadAsync())throw new InvalidOperationException("Сессия завершена. Войдите заново.");
                return new(r.GetString(0),r.GetString(1));
            }
            finally{operations.Release();}
        }

        // A successful OTP challenge is verified by the trusted client before
        // this call. The SQL function checks the same account/session/contact
        // again, updates the password and revokes sessions in one transaction.
        internal async Task ChangePasswordAsync(long accountId,string channel,string contact,string password,bool logoutAll)
        {
            if(password.Length is <8 or >128||string.IsNullOrWhiteSpace(password))
                throw new InvalidOperationException("Пароль должен содержать от 8 до 128 символов.");
            var credential=await Task.Run(()=>HockeyUserDatabase.HashPassword(password));
            await operations.WaitAsync();
            try
            {
                var entry=vault.Entries.FirstOrDefault(e=>e.Id==accountId)
                    ??throw new InvalidOperationException("Сессия завершена. Войдите заново.");
                await using(var c=await OpenAsync())
                await using(var cmd=Command(c,"SELECT public.hockey_change_password(@account,@device,@digest,@channel,@contact,@salt,@hash,@iterations,@keep)",
                    ("account",accountId),("device",vault.Device),("digest",SHA256.HashData(entry.Token)),
                    ("channel",channel),("contact",contact),("salt",credential.Salt),("hash",credential.Hash),
                    ("iterations",credential.Iterations),("keep",!logoutAll)))
                    await cmd.ExecuteNonQueryAsync();
                if(logoutAll)
                {
                    var next=vault with{Entries=vault.Entries.Where(x=>x.Id!=accountId).ToList(),
                        ActiveAccountId=vault.ActiveAccountId==accountId?null:vault.ActiveAccountId};
                    try{await Task.Run(()=>Save(next));Warning=null;}
                    catch(Exception error) when(error is IOException or UnauthorizedAccessException or CryptographicException)
                    {Warning="Пароль изменён, серверные сессии завершены; локальное хранилище не обновилось.";}
                    vault=next;CryptographicOperations.ZeroMemory(entry.Token);
                }
            }
            finally
            {
                CryptographicOperations.ZeroMemory(credential.Salt);
                CryptographicOperations.ZeroMemory(credential.Hash);
                operations.Release();
            }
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
