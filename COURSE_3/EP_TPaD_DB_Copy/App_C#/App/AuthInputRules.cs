using System.Net.Mail;

namespace LP_PopovD_App
{
    internal static class AuthInputRules
    {
        internal static (int Field, string Message) Validate(bool registration, string login, string password, string email)
        {
            if (string.IsNullOrWhiteSpace(login)) return (0, "Введите логин.");
            if (login.Trim().Length > 64) return (0, "Логин не длиннее 64 символов.");
            if (string.IsNullOrWhiteSpace(password)) return (1, "Введите пароль.");
            if (password.Length > 128) return (1, "Пароль не длиннее 128 символов.");
            if (login.Any(char.IsControl)) return (0, "Логин не должен содержать управляющие символы.");
            if (registration && (email.Trim().Length > 254 || !MailAddress.TryCreate(email.Trim(), out MailAddress? address) ||
                address.Address != email.Trim()))
                return (2, "Проверьте адрес электронной почты.");
            if (registration && password.Length < 8)
                return (1, "Пароль должен содержать минимум 8 символов.");
            return (-1, "");
        }
    }
}
