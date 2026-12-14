using System.Security.Cryptography;
using System.Text;
using System.Net.Mail;

Console.Write("Role (manager / administrator): ");
string role=(Console.ReadLine()??"").Trim();
if(role is not ("manager" or "administrator")) { Console.WriteLine("Invalid role."); return; }
Console.Write("Login: "); string login=(Console.ReadLine()??"").Trim();
Console.Write("Email: "); string email=(Console.ReadLine()??"").Trim();
if(login.Length is <1 or >64 || email.Length>254 || !MailAddress.TryCreate(email,out var address) || address.Address!=email)
{ Console.WriteLine("Invalid login or email."); return; }
Console.Write("Password (min 15 characters, not echoed): ");
var password=new StringBuilder();
while(true)
{
    var key=Console.ReadKey(true);
    if(key.Key==ConsoleKey.Enter)break;
    if(key.Key==ConsoleKey.Backspace){if(password.Length>0)password.Length--;continue;}
    if(!char.IsControl(key.KeyChar)&&password.Length<128)password.Append(key.KeyChar);
}
Console.WriteLine();
if(password.Length<15){password.Clear();Console.WriteLine("Password too short.");return;}
byte[] salt=RandomNumberGenerator.GetBytes(24);
byte[] hash=Rfc2898DeriveBytes.Pbkdf2(password.ToString(),salt,600_000,HashAlgorithmName.SHA256,32);
password.Clear();
string Hex(byte[] bytes)=>Convert.ToHexString(bytes).ToLowerInvariant();
string Literal(string value)=>"convert_from(decode('"+Hex(Encoding.UTF8.GetBytes(value))+"','hex'),'UTF8')";
Console.WriteLine("Run as PostgreSQL owner in pgAdmin, not as hockey_app:");
Console.WriteLine($"INSERT INTO public.hockey_account(login,email,password_salt,password_hash,password_iterations,role) VALUES ({Literal(login)},{Literal(email)},decode('{Hex(salt)}','hex'),decode('{Hex(hash)}','hex'),600000,'{role}');");
CryptographicOperations.ZeroMemory(hash);
Console.WriteLine("Do not commit generated SQL. Press Enter to close.");Console.ReadLine();
