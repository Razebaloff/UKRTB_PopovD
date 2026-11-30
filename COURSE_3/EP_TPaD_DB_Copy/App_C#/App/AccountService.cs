using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using MailKit.Security;
using Microsoft.Data.Sqlite;
using Npgsql;
using System.Data.Common;
using MimeKit;

namespace LP_PopovD_App
{
    internal enum EmailCodePurpose { Registration, Login }

    // PostgreSQL используется в приложении; SQLite только для изолированных тестов с явным путём.
    // Пароль хранится только как PBKDF2-HMAC-SHA256 с индивидуальной солью.
    internal sealed class HockeyUserDatabase
    {
        private const int Iterations = 600_000;
        private readonly string connectionString;
        private readonly bool sqlite;

        internal string DatabasePath { get; }

        internal HockeyUserDatabase(string? databasePath = null)
        {
            sqlite = databasePath != null;
            DatabasePath = databasePath ?? string.Empty;
            if (!sqlite)
            {
                connectionString = Environment.GetEnvironmentVariable("HOCKEY_DB_CONNECTION") ?? string.Empty;
                return;
            }
            string? folder = Path.GetDirectoryName(DatabasePath);
            if (folder != null) Directory.CreateDirectory(folder);
            connectionString = new SqliteConnectionStringBuilder
            {
                DataSource = DatabasePath,
                Mode = SqliteOpenMode.ReadWriteCreate,
                Pooling = true
            }.ToString();
        }

        private async Task<DbConnection> OpenAsync()
        {
            if (!sqlite && string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException("Подключение PostgreSQL не настроено. Укажите HOCKEY_DB_CONNECTION.");
            DbConnection connection = sqlite ? new SqliteConnection(connectionString) : new NpgsqlConnection(connectionString);
            try
            {
                await connection.OpenAsync();
                if (!sqlite) return connection;
                using DbCommand init = connection.CreateCommand();
                init.CommandText = """
                    CREATE TABLE IF NOT EXISTS Users (
                        Id INTEGER PRIMARY KEY,
                        Login TEXT NOT NULL COLLATE NOCASE UNIQUE,
                        Email TEXT NOT NULL COLLATE NOCASE UNIQUE,
                        PasswordSalt BLOB NOT NULL,
                        PasswordHash BLOB NOT NULL,
                        PasswordIterations INTEGER NOT NULL,
                        RegisteredUtc TEXT NOT NULL
                    );
                    """;
                await init.ExecuteNonQueryAsync();
                return connection;
            }
            catch
            {
                await connection.DisposeAsync();
                throw;
            }
        }

        private static void Bind(DbCommand command, string name, object value)
        {
            DbParameter parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value;
            command.Parameters.Add(parameter);
        }

        internal async Task<bool> ExistsAsync(string login, string email)
        {
            await using DbConnection db = await OpenAsync();
            await using DbCommand command = db.CreateCommand();
            command.CommandText = sqlite ? "SELECT EXISTS(SELECT 1 FROM Users WHERE Login = @login OR Email = @email)" :
                "SELECT EXISTS(SELECT 1 FROM public.hockey_account WHERE lower(login) = lower(@login) OR lower(email) = lower(@email))";
            Bind(command, "login", login.Trim());
            Bind(command, "email", email.Trim());
            return Convert.ToInt32(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture) == 1;
        }

        internal static (byte[] Salt, byte[] Hash, int Iterations) HashPassword(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(24);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
            return (salt, hash, Iterations);
        }

        internal async Task<string?> VerifyLoginAsync(string login, string password)
        {
            await using DbConnection db = await OpenAsync();
            await using DbCommand command = db.CreateCommand();
            command.CommandText = sqlite ? "SELECT Email, PasswordSalt, PasswordHash, PasswordIterations FROM Users WHERE Login = @login LIMIT 1" :
                "SELECT email, password_salt, password_hash, password_iterations FROM public.hockey_account WHERE lower(login) = lower(@login) LIMIT 1";
            Bind(command, "login", login.Trim());
            await using DbDataReader row = await command.ExecuteReaderAsync();
            if (!await row.ReadAsync()) return null;
            string email = row.GetString(0);
            byte[] salt = (byte[])row.GetValue(1);
            byte[] storedHash = (byte[])row.GetValue(2);
            int work = row.GetInt32(3);
            if (work < 100_000 || work > 2_000_000 || storedHash.Length != 32) return null;
            byte[] calculated = Rfc2898DeriveBytes.Pbkdf2(password, salt, work, HashAlgorithmName.SHA256, 32);
            try
            {
                return CryptographicOperations.FixedTimeEquals(calculated, storedHash) ? email : null;
            }
            finally { CryptographicOperations.ZeroMemory(calculated); }
        }

        internal async Task InsertAsync(string login, string email, byte[] salt, byte[] hash, int iterations)
        {
            await using DbConnection db = await OpenAsync();
            await using DbCommand command = db.CreateCommand();
            command.CommandText = sqlite ? "INSERT INTO Users(Login, Email, PasswordSalt, PasswordHash, PasswordIterations, RegisteredUtc) VALUES (@login, @email, @salt, @hash, @iterations, @time)" :
                "INSERT INTO public.hockey_account(login,email,password_salt,password_hash,password_iterations) VALUES (@login,@email,@salt,@hash,@iterations)";
            Bind(command, "login", login.Trim());
            Bind(command, "email", email.Trim());
            Bind(command, "salt", salt);
            Bind(command, "hash", hash);
            Bind(command, "iterations", iterations);
            if (sqlite) Bind(command, "time", DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture));
            try { await command.ExecuteNonQueryAsync(); }
            catch (DbException ex) when (ex is SqliteException { SqliteErrorCode: 19 } || ex is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                throw new InvalidOperationException("Логин или электронная почта уже зарегистрированы.", ex);
            }
        }
    }

    // Настраиваемая SMTP-доставка: без настроенного SMTP код НЕ считается отправленным.
    internal static class HockeyVerificationMail
    {
        internal static bool IsConfigured =>
            !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("HOCKEY_SMTP_HOST")) &&
            !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("HOCKEY_SMTP_USER")) &&
            !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("HOCKEY_SMTP_PASSWORD")) &&
            !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("HOCKEY_SMTP_FROM"));

        internal static async Task SendAsync(string email, string code, EmailCodePurpose purpose)
        {
            if (!IsConfigured)
                throw new InvalidOperationException(
                    "Отправка почты не настроена. Укажите HOCKEY_SMTP_HOST, USER, PASSWORD и FROM.");

            string host = Environment.GetEnvironmentVariable("HOCKEY_SMTP_HOST")!.Trim();
            string user = Environment.GetEnvironmentVariable("HOCKEY_SMTP_USER")!.Trim();
            string secret = Environment.GetEnvironmentVariable("HOCKEY_SMTP_PASSWORD")!;
            string from = Environment.GetEnvironmentVariable("HOCKEY_SMTP_FROM")!.Trim();
            string portText = Environment.GetEnvironmentVariable("HOCKEY_SMTP_PORT") ?? "587";
            if (!int.TryParse(portText, out int port) || port is < 1 or > 65535)
                throw new InvalidOperationException("Некорректный HOCKEY_SMTP_PORT.");

            MimeMessage message = new();
            message.From.Add(MailboxAddress.Parse(from));
            message.To.Add(MailboxAddress.Parse(email));
            message.Subject = "Территория хоккея — код подтверждения";
            message.Body = new TextPart("plain")
            {
                Text = $"Код для {(purpose == EmailCodePurpose.Registration ? "регистрации" : "входа")}: {code}\n" +
                       "Он действует 10 минут. Никому его не сообщайте.\n" +
                       "Если запрос сделали не вы, проигнорируйте письмо."
            };

            using MailKit.Net.Smtp.SmtpClient smtp = new();
            smtp.Timeout = 15_000;
            // Никакого нешифрованного SMTP или обхода проверки сертификата.
            await smtp.ConnectAsync(host, port,
                port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls);
            await smtp.AuthenticateAsync(user, secret);
            await smtp.SendAsync(message);
            await smtp.DisconnectAsync(true);
        }
    }

    // Подтверждение почты не хранит OTP или пароль открытым текстом и
    // действует только в запущенном экземпляре приложения.
    internal sealed class HockeyAccountService
    {
        private sealed class PendingCode
        {
            internal required EmailCodePurpose Purpose;
            internal required string Login;
            internal required string Email;
            internal required byte[] Secret;
            internal required byte[] Digest;
            internal required DateTimeOffset ExpiresAt;
            internal byte[]? PasswordSalt;
            internal byte[]? PasswordHash;
            internal int Iterations;
            internal int Failures;

            internal void Clear()
            {
                CryptographicOperations.ZeroMemory(Secret);
                CryptographicOperations.ZeroMemory(Digest);
                if (PasswordHash != null) CryptographicOperations.ZeroMemory(PasswordHash);
                if (PasswordSalt != null) CryptographicOperations.ZeroMemory(PasswordSalt);
            }
        }

        private PendingCode? pending;
        private DateTimeOffset lastSent;
        // Временный режим прототипа: письмо НЕ отправляется, а любое
        // непустое значение поля кода подходит для регистрации и входа.
        // Реальную SMTP-проверку можно вернуть, переключив режим явно.
        internal const bool DemoVerificationEnabled = false;

        private readonly HockeyUserDatabase database;
        private readonly Func<string, string, EmailCodePurpose, Task> deliver;
        private readonly bool demoCodeMode;

        internal HockeyAccountService(HockeyUserDatabase? database = null,
            Func<string, string, EmailCodePurpose, Task>? deliver = null,
            bool demoCodeMode = DemoVerificationEnabled)
        {
            this.database = database ?? new HockeyUserDatabase();
            this.deliver = deliver ?? HockeyVerificationMail.SendAsync;
            this.demoCodeMode = demoCodeMode;
        }

        internal bool RegistrationCodeRequested => pending?.Purpose == EmailCodePurpose.Registration;
        internal bool LoginCodeRequested => pending?.Purpose == EmailCodePurpose.Login;

        internal void Reset()
        {
            pending?.Clear();
            pending = null;
        }

        private void CheckCooldown()
        {
            if (DateTimeOffset.UtcNow - lastSent < TimeSpan.FromSeconds(60))
                throw new InvalidOperationException("Повторный код можно запросить через 60 секунд.");
        }

        private async Task SendCodeAsync(EmailCodePurpose purpose, string login, string email,
            (byte[] Salt, byte[] Hash, int Iterations)? credential = null)
        {
            if (!demoCodeMode) CheckCooldown();
            // В демонстрационном режиме нет ни генерации OTP, ни
            // сетевого запроса, ни требования к SMTP-конфигурации.
            string? code = demoCodeMode ? null :
                RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
            byte[] secret = demoCodeMode ? Array.Empty<byte>() : RandomNumberGenerator.GetBytes(32);
            byte[] digest = demoCodeMode ? Array.Empty<byte>() : HashCode(secret, code!);

            PendingCode candidate = new()
            {
                Purpose = purpose,
                Login = login.Trim(),
                Email = email.Trim(),
                Secret = secret,
                Digest = digest,
                ExpiresAt = demoCodeMode ? DateTimeOffset.MaxValue : DateTimeOffset.UtcNow.AddMinutes(10),
                PasswordSalt = credential?.Salt,
                PasswordHash = credential?.Hash,
                Iterations = credential?.Iterations ?? 0
            };

            if (!demoCodeMode)
            {
                try { await deliver(email, code!, purpose); }
                catch { candidate.Clear(); throw; }
            }

            Reset();
            pending = candidate;
            if (!demoCodeMode) lastSent = DateTimeOffset.UtcNow;
        }

        private static byte[] HashCode(byte[] secret, string code)
        {
            using HMACSHA256 hmac = new(secret);
            return hmac.ComputeHash(Encoding.ASCII.GetBytes(code));
        }

        internal async Task RequestRegistrationAsync(string login, string password, string email)
        {
            if (await database.ExistsAsync(login, email))
                throw new InvalidOperationException("Логин или электронная почта уже зарегистрированы.");
            // PBKDF2 намеренно выполняется вне UI-потока.
            var credential = await Task.Run(() => HockeyUserDatabase.HashPassword(password));
            await SendCodeAsync(EmailCodePurpose.Registration, login, email, credential);
        }

        // Временный сценарий входа из прототипа: пользователь может
        // ввести произвольный логин и пароль. База при этом НЕ меняется,
        // в рабочем приложении данный режим отключён.
        internal Task RequestDemoLoginAsync(string login)
        {
            if (!demoCodeMode)
                throw new InvalidOperationException("Демонстрационный вход отключён.");
            if (string.IsNullOrWhiteSpace(login))
                throw new InvalidOperationException("Введите логин.");
            return SendCodeAsync(EmailCodePurpose.Login, login.Trim(), "");
        }

        internal async Task RequestLoginAsync(string login, string password)
        {
            string? email = await database.VerifyLoginAsync(login, password);
            if (email == null)
                throw new InvalidOperationException("Неверный логин или пароль.");
            await SendCodeAsync(EmailCodePurpose.Login, login, email);
        }

        private PendingCode Confirm(string code, EmailCodePurpose purpose)
        {
            PendingCode? entry = pending;
            if (entry == null || entry.Purpose != purpose)
                throw new InvalidOperationException("Сначала откройте поле кода.");
            if (demoCodeMode)
            {
                if (string.IsNullOrWhiteSpace(code))
                    throw new InvalidOperationException("Введите любое непустое значение кода.");
                return entry;
            }
            if (DateTimeOffset.UtcNow > entry.ExpiresAt)
            {
                Reset();
                throw new InvalidOperationException("Срок действия кода истёк. Запросите новый.");
            }
            if (entry.Failures >= 5)
            {
                Reset();
                throw new InvalidOperationException("Превышено число попыток. Запросите новый код.");
            }
            bool matches = false;
            if (code.Length == 6 && code.All(char.IsAsciiDigit))
            {
                using HMACSHA256 hmac = new(entry.Secret);
                byte[] actual = hmac.ComputeHash(Encoding.ASCII.GetBytes(code));
                matches = CryptographicOperations.FixedTimeEquals(actual, entry.Digest);
                CryptographicOperations.ZeroMemory(actual);
            }
            if (!matches)
            {
                entry.Failures++;
                if (entry.Failures >= 5) Reset();
                throw new InvalidOperationException("Неверный код подтверждения.");
            }
            return entry;
        }

        internal async Task CompleteRegistrationAsync(string code)
        {
            PendingCode entry = Confirm(code, EmailCodePurpose.Registration);
            await database.InsertAsync(entry.Login, entry.Email,
                entry.PasswordSalt!, entry.PasswordHash!, entry.Iterations);
            Reset();
            // После успешной регистрации разрешаем немедленно запросить
            // ОТДЕЛЬНЫЙ код для первого входа в созданную учётную запись.
            lastSent = DateTimeOffset.MinValue;
        }

        internal void CompleteLogin(string code)
        {
            _ = Confirm(code, EmailCodePurpose.Login);
            Reset();
        }
    }
}
