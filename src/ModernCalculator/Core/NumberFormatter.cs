using System.Globalization;
using System.Numerics;
using System.Text;

namespace ModernCalculator.Core
{
    /// <summary>Wandelt Zahlen in die angezeigte Schreibweise um (Punkt als Dezimaltrennzeichen).</summary>
    public static class NumberFormatter
    {
        /// <summary>Maximal angezeigte signifikante Stellen.</summary>
        public const int DisplayDigits = 20;
        private const int MinPlainExponent = -7;

        public static string Format(Number value)
        {
            if (value.IsZero) return "0";
            BigInteger mantissa;
            int exponent;
            value.ToScientific(DisplayDigits, out mantissa, out exponent);
            string sign = mantissa.Sign < 0 ? "-" : "";
            string digits = BigInteger.Abs(mantissa).ToString(CultureInfo.InvariantCulture).TrimEnd('0');

            if (exponent >= DisplayDigits || exponent < MinPlainExponent)
            {
                string fraction = digits.Length > 1 ? "." + digits.Substring(1) : "";
                return sign + digits[0] + fraction + "E" + (exponent < 0 ? "-" : "+")
                    + System.Math.Abs(exponent).ToString(CultureInfo.InvariantCulture);
            }
            if (exponent < 0) return sign + "0." + new string('0', -exponent - 1) + digits;
            if (digits.Length <= exponent + 1) return sign + digits.PadRight(exponent + 1, '0');
            return sign + digits.Insert(exponent + 1, ".");
        }

        public static string FormatGrouped(Number value) { return Group(Format(value)); }

        /// <summary>Fügt Tausendertrennzeichen in den ganzzahligen Teil ein und lässt den Rest unverändert.</summary>
        public static string Group(string text)
        {
            if (text.IndexOf('E') >= 0) return text;
            int start = text.StartsWith("-") ? 1 : 0;
            int point = text.IndexOf('.');
            var result = new StringBuilder(text);
            for (int i = (point < 0 ? text.Length : point) - 3; i > start; i -= 3) result.Insert(i, ',');
            return result.ToString();
        }
    }
}
