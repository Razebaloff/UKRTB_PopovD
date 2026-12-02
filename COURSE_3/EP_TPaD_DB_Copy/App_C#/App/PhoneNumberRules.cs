namespace LP_PopovD_App
{
    internal static class PhoneNumberRules
    {
        // Stored in international form. Blank is allowed for existing customers.
        // This is format validation, not proof of ownership.
        internal static string Normalize(string value)
        {
            value=value.Trim();
            if(value.Length==0)return "";
            if(value.Length>40||value.Any(c=>!char.IsAsciiDigit(c)&&c is not ('+' or ' ' or '-' or '(' or ')')))
                throw new InvalidOperationException("Введите телефон в международном формате, например +7 900 123-45-67.");
            string compact=new(value.Where(c=>char.IsAsciiDigit(c)||c=='+').ToArray());
            if(compact.Length==11&&compact[0] is '7' or '8')compact="+7"+compact[1..];
            if(compact.Length is <8 or >16||compact[0]!='+'||compact[1]=='0'||compact[1..].Any(c=>!char.IsAsciiDigit(c)))
                throw new InvalidOperationException("Введите телефон в международном формате: + и от 7 до 15 цифр.");
            return compact;
        }
    }
}
