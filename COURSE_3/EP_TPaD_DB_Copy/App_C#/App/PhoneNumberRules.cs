namespace LP_PopovD_App
{
    internal static class PhoneNumberRules
    {
        internal static string FormatRussianPartial(string value)
        {
            value=value.Trim();
            // Never silently repair a malformed or overlong pasted number.
            if(value.Any(c=>!char.IsAsciiDigit(c)&&c is not ('+' or ' ' or '-' or '(' or ')'))||
                value.Count(c=>c=='+')>1||value.Contains('+')&&!value.StartsWith("+",StringComparison.Ordinal))
                return value;
            string digits=new(value.Where(char.IsAsciiDigit).ToArray());
            if(digits.Length==0)return value=="+"?"+":"";
            if(digits.Length>11)return value;
            // Russian trunk prefix 8 and country code 7 map to +7 immediately.
            // A literal +8 is a different country prefix; do not rewrite it.
            if(digits[0] is not ('7' or '8')||value.StartsWith("+8",StringComparison.Ordinal))return value;
            string national=digits[1..];
            var result=new System.Text.StringBuilder("+7");
            for(int i=0;i<national.Length;i++)
            {
                if(i is 0 or 3 or 6 or 8)result.Append(' ');
                result.Append(national[i]);
            }
            return result.ToString();
        }
        internal static string NormalizeRussian(string value)
        {
            string normalized=Normalize(value);
            if(normalized.Length!=12||!normalized.StartsWith("+7",StringComparison.Ordinal))
                throw new InvalidOperationException("Введите номер в формате +7 XXX XXX XX XX (11 цифр).");
            return normalized;
        }
        internal static string Display(string value)=>value.StartsWith("+7",StringComparison.Ordinal)&&value.Length==12
            ?FormatRussianPartial(value):value;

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
