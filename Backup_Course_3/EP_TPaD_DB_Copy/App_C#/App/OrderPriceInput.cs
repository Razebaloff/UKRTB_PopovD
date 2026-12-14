using System.Globalization;
using System.Text.RegularExpressions;

namespace LP_PopovD_App
{
    internal static class OrderPriceInput
    {
        internal static bool TryParse(string text,out decimal value,out string error)
        {
            value=0;error="";
            string input=text.Trim();
            if(input.Length==0){error="Укажите стоимость.";return false;}
            if(input.StartsWith("-",StringComparison.Ordinal)){error="Стоимость не может быть отрицательной.";return false;}
            if(!Regex.IsMatch(input,@"^[0-9]+([.,][0-9]{1,2})?$"))
            {error="Введите число с не более чем двумя знаками после запятой.";return false;}
            if(!decimal.TryParse(input.Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out value)
                ||value>9999999999.99m)
            {error="Стоимость должна быть от 0 до 9 999 999 999,99 ₽.";return false;}
            return true;
        }
    }
}
