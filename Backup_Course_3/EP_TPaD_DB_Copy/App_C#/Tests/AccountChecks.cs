using LP_PopovD_App;

int tests = 0;
void Check(bool good, string description)
{
    if (!good) throw new Exception(description);
    tests++;
}

string folder = Path.Combine(Path.GetTempPath(), "hockey-accounts-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(folder);
try
{
    string path = Path.Combine(folder, "users.db");
    HockeyUserDatabase db = new(path);
    string? delivered = null;
    EmailCodePurpose lastPurpose = default;
    string? deliveredTo = null;
    Task Deliver(string email, string code, EmailCodePurpose purpose)
    {
        deliveredTo = email;
        delivered = code;
        lastPurpose = purpose;
        return Task.CompletedTask;
    }

    HockeyAccountService registration = new(db, Deliver, demoCodeMode: false);
    Check(!registration.RegistrationCodeRequested, "No code requested initially");
    Check(PhoneNumberRules.FormatRussianPartial("8")=="+7","Prefix converted immediately");
    Check(PhoneNumberRules.FormatRussianPartial("89001234567")=="+7 900 123 45 67","Russian display format");
    Check(PhoneNumberRules.NormalizeRussian("+7 900 123 45 67")=="+79001234567","Normalized phone");
    Check(PhoneNumberRules.FormatRussianPartial("890012345678")=="890012345678","Overlong number not truncated");
    Check(PhoneNumberRules.FormatRussianPartial("+8 900 123 45 67")=="+8 900 123 45 67","Different prefix not silently replaced");
    Check(PhoneNumberRules.FormatRussianPartial("8abc9001234567")=="8abc9001234567","Malformed paste not silently repaired");
    try{PhoneNumberRules.NormalizeRussian("+7 900");throw new Exception("Incomplete phone accepted");}
    catch(InvalidOperationException){tests++;}
    var profile = new RegistrationProfile(" Иванов ", " Иван ", "Иванович","8 900 123 45 67");
    try
    {
        await registration.RequestRegistrationAsync("EmptyProfile", "strong-password-0123", "empty@example.com", new RegistrationProfile(" ", "Иван", ""));
        throw new Exception("Empty profile accepted");
    }
    catch (InvalidOperationException) { tests++; }
    Check(!registration.RegistrationCodeRequested && delivered == null, "Incomplete profile rejected before OTP");
    try
    {
        await registration.RequestRegistrationAsync("NoPhone","strong-password-0123","phone@example.com",
            new RegistrationProfile("Иванов","Иван",""));
        throw new Exception("Missing phone accepted");
    }
    catch(InvalidOperationException){tests++;}
    Check(delivered==null&&!registration.RegistrationCodeRequested,"Missing phone rejected before sending");
    foreach(var invalid in new[]{("", "strong-password-0123", "x@example.com"),("Test", "short", "x@example.com"),("Test", "strong-password-0123", "invalid-mail"),("Test", new string('a',129), "x@example.com")})
    {
        try { await registration.RequestRegistrationAsync(invalid.Item1,invalid.Item2,invalid.Item3,profile); throw new Exception("Invalid registration accepted"); }
        catch(InvalidOperationException){tests++;}
        Check(!registration.RegistrationCodeRequested && delivered==null,"Invalid credentials rejected before OTP");
    }
    await registration.RequestRegistrationAsync("HockeyPlayer", "strong-password-0123", "player@example.com", profile);
    Check(registration.RegistrationCodeRequested, "Registration code requested");
    Check(deliveredTo == "+79001234567" && delivered?.Length == 6 &&
        delivered.All(char.IsAsciiDigit) && lastPurpose == EmailCodePurpose.Registration,
        "Six-digit registration code delivered");
    try
    {
        await registration.CompleteRegistrationAsync("000000" == delivered ? "000001" : "000000");
        throw new Exception("Registration accepted wrong OTP");
    }
    catch (InvalidOperationException) { tests++; }
    Check(await db.VerifyLoginAsync("HockeyPlayer", "strong-password-0123") == null,
        "No database record before SMS confirmation");
    Check(await registration.CompleteRegistrationAsync(delivered!)=="HockeyPlayer","Registration returns verified identity");
    Check(!registration.RegistrationCodeRequested, "OTP consumed");
    Check(await db.VerifyLoginAsync("HockeyPlayer", "strong-password-0123") == "player@example.com",
        "Verified registration stored in SQLite");
    using (var verify = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=" + path))
    {
        verify.Open(); using var cmd = verify.CreateCommand();
        cmd.CommandText = "SELECT LastName, FirstName, MiddleName, Phone FROM Users WHERE Login = 'HockeyPlayer'";
        using var row = cmd.ExecuteReader();
        Check(row.Read() && row.GetString(0) == "Иванов" && row.GetString(1) == "Иван" && row.GetString(2) == "Иванович" && row.GetString(3)=="+79001234567", "Profile and phone saved atomically with account");
    }
    Check(await db.VerifyLoginAsync("HockeyPlayer", "wrong-password") == null,
        "Wrong password rejected");
    Check(await db.VerifyLoginAsync("hockeyplayer", "strong-password-0123") == "player@example.com",
        "Login comparison case-insensitive");
    // Проверяем, что SQL-подобный текст остаётся данными, а не условием авторизации.
    Check(await db.VerifyLoginAsync("' OR '1'='1", "strong-password-0123") == null,
        "SQL-like login cannot bypass authorization");
    Check(await db.VerifyLoginAsync("HockeyPlayer", "' OR '1'='1") == null,
        "SQL-like password cannot bypass authorization");
    Check(!await db.ExistsAsync("' OR '1'='1", "notregistered@example.invalid"),
        "SQL-like login cannot change the existence query");
    // Close idle pooled SQLite connections before the raw-file assertion on Windows.
    Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
    byte[] bytes = File.ReadAllBytes(path);
    Check(!System.Text.Encoding.UTF8.GetString(bytes).Contains("strong-password-0123"),
        "Plaintext password absent from SQLite file");

    HockeyAccountService second = new(db, Deliver, demoCodeMode: false);
    try
    {
        await second.RequestRegistrationAsync("HOCKEYPLAYER", "some-other-password", "different@example.com", profile);
        throw new Exception("Duplicate login accepted");
    }
    catch (InvalidOperationException) { tests++; }

    try
    {
        await second.RequestLoginAsync("HockeyPlayer", "bad-pass");
        throw new Exception("Wrong login credentials accepted");
    }
    catch (InvalidOperationException) { tests++; }

    HockeyAccountService login = new(db, Deliver, demoCodeMode: false);
    await login.RequestLoginAsync("HockeyPlayer", "strong-password-0123");
    Check(login.LoginCodeRequested && deliveredTo == "player@example.com" &&
        lastPurpose == EmailCodePurpose.Login, "Login OTP only to stored email");
    try
    {
        login.CompleteLogin("000000" == delivered ? "000001" : "000000");
        throw new Exception("Invalid login OTP accepted");
    }
    catch (InvalidOperationException) { tests++; }
    Check(login.CompleteLogin(delivered!)=="HockeyPlayer","Login returns verified pending identity");
    Check(!login.LoginCodeRequested, "Login OTP consumed and successful");
    Check(login.LastVerifiedEmail=="player@example.com","Successful real OTP binds verified email");
    // Демонстрационный режим по умолчанию: никакой SMTP-отправки,
    // любое НЕПУСТОЕ значение кода, запись в настоящую SQLite.
    int unexpectedDeliveries = 0;
    Task NoMail(string destination, string oneTimeCode, EmailCodePurpose purpose)
    {
        unexpectedDeliveries++;
        return Task.CompletedTask;
    }
    HockeyAccountService demoRegistration = new(db, NoMail, demoCodeMode: true);
    await demoRegistration.RequestRegistrationAsync(
        "DemoHockey", "demo-strong-password", "demo@example.com", new RegistrationProfile("Петров", "Пётр", "", "+7 900 000 00 01"));
    Check(demoRegistration.RegistrationCodeRequested,
        "Demo registration opens code step without email");
    Check(unexpectedDeliveries == 0, "Demo never sends email");
    try
    {
        await demoRegistration.CompleteRegistrationAsync("   ");
        throw new Exception("Blank demo code accepted");
    }
    catch (InvalidOperationException) { tests++; }
    Check(await db.VerifyLoginAsync("DemoHockey", "demo-strong-password") == null,
        "Account is not created until any nonempty demo code");
    await demoRegistration.CompleteRegistrationAsync("любые буквы и символы!");
    Check(await db.VerifyLoginAsync("DemoHockey", "demo-strong-password") == "demo@example.com",
        "Demo registration persists account after arbitrary code");
    Check(!demoRegistration.RegistrationCodeRequested, "Demo registration step consumed");

    HockeyAccountService demoLogin = new(db, NoMail, demoCodeMode: true);
    try
    {
        await demoLogin.RequestLoginAsync("DemoHockey", "incorrect");
        throw new Exception("Demo bypassed database password check");
    }
    catch (InvalidOperationException) { tests++; }
    await demoLogin.RequestLoginAsync("DemoHockey", "demo-strong-password");
    Check(demoLogin.LoginCodeRequested && unexpectedDeliveries == 0,
        "Demo login checks saved credentials and does not email");
    demoLogin.CompleteLogin("непустой код 42!");
    Check(demoLogin.LastVerifiedEmail==null,"Demo login never verifies email");
    Check(!demoLogin.LoginCodeRequested && unexpectedDeliveries == 0,
        "Any nonblank demo code finishes login without SMTP");

    // Старый режим входа из макета: произвольный логин, пароль и
    // формальный код. Регистрация с SQLite при этом остаётся настоящей.
    HockeyAccountService guestLogin = new(db, NoMail, demoCodeMode: true);
    Check(await db.VerifyLoginAsync("RandomGuest", "any-pass") == null,
        "Произвольный логин отсутствует в базе до демонстрационного входа");
    await guestLogin.RequestDemoLoginAsync("RandomGuest");
    Check(guestLogin.LoginCodeRequested && unexpectedDeliveries == 0,
        "Временный вход открывает поле кода без обращения к SMTP");
    guestLogin.CompleteLogin("буквы-и-цифры 123");
    Check(!guestLogin.LoginCodeRequested && unexpectedDeliveries == 0,
        "Произвольный код завершает демонстрационный вход");
    Check(await db.VerifyLoginAsync("RandomGuest", "any-pass") == null,
        "Демонстрационный вход не создаёт фальшивую запись в базе");

    Console.WriteLine($"Passed: {tests} SQLite and OTP checks.");
}
finally
{
    // На Windows пул SQLite может удерживать файл после Dispose.
    // Закрываем пул до удаления временной тестовой базы.
    Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
    Directory.Delete(folder, recursive: true);
}
