using System;
using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;

namespace ModernCalculator.Core
{
    /// <summary>
    /// Unveränderliche Zahl als gekürzter Bruch. Grundrechenarten sind dadurch exakt (1 ÷ 3 × 3 = 1).
    /// Irrationale oder sehr lange Werte werden auf <see cref="WorkingDigits"/> Stellen gerundet und
    /// als nicht exakt markiert.
    /// </summary>
    public sealed class Number
    {
        /// <summary>Signifikante Stellen gerundeter Zwischenergebnisse.</summary>
        public const int WorkingDigits = 100;
        /// <summary>Beträge ab 10^MaxExponent gelten als zu groß, unter 10^-MaxExponent als null.</summary>
        public const int MaxExponent = 10000;

        // Brüche, deren Zähler und Nenner zusammen mehr Bytes belegen, werden gerundet.
        private const int MaxExactBytes = 200;
        // Differenzen ungenauer Werte unterhalb dieser relativen Größe sind reines Rundungsrauschen.
        private const int NoiseDigits = 60;

        private static readonly Regex NumberPattern = new Regex(
            @"^(-?)([0-9]*)(?:\.([0-9]*))?(?:E([+-]?[0-9]{1,5}))?$", RegexOptions.CultureInvariant);

        private readonly BigInteger _numerator;
        private readonly BigInteger _denominator; // immer positiv
        private readonly bool _isExact;

        public static readonly Number Zero = new Number(BigInteger.Zero, BigInteger.One, true);
        public static readonly Number One = new Number(BigInteger.One, BigInteger.One, true);
        public static readonly Number Hundred = new Number(new BigInteger(100), BigInteger.One, true);
        public static readonly Number Pi = Approximate(
            BigInteger.Parse("31415926535897932384626433832795028841971693993751058209749445923078164062862089986280348253421170680"),
            PowerOfTen(100));

        private Number(BigInteger numerator, BigInteger denominator, bool isExact)
        {
            _numerator = numerator;
            _denominator = denominator;
            _isExact = isExact;
        }

        public bool IsZero { get { return _numerator.IsZero; } }
        public bool IsNegative { get { return _numerator.Sign < 0; } }
        private bool IsInteger { get { return _denominator.IsOne; } }

        #region Erzeugen

        private static Number Create(BigInteger numerator, BigInteger denominator, bool isExact)
        {
            if (denominator.IsZero) throw new CalculationException(ErrorMessages.DivideByZero);
            if (numerator.IsZero) return Zero;
            if (denominator.Sign < 0) { numerator = -numerator; denominator = -denominator; }

            BigInteger divisor = BigInteger.GreatestCommonDivisor(numerator, denominator);
            var result = new Number(numerator / divisor, denominator / divisor, isExact);

            int exponent = result.GetExponent();
            if (exponent >= MaxExponent) throw new CalculationException(ErrorMessages.Overflow);
            if (exponent < -MaxExponent) return Zero;
            return result.ByteSize > MaxExactBytes ? result.Round() : result;
        }

        /// <summary>Erzeugt einen gerundeten, als ungenau markierten Wert.</summary>
        private static Number Approximate(BigInteger numerator, BigInteger denominator)
        {
            Number value = Create(numerator, denominator, false);
            return value.IsZero ? value : value.Round();
        }

        private int ByteSize
        {
            get { return _numerator.ToByteArray().Length + _denominator.ToByteArray().Length; }
        }

        private Number Round()
        {
            BigInteger mantissa;
            int exponent;
            ToScientific(WorkingDigits, out mantissa, out exponent);
            int shift = exponent - WorkingDigits + 1;
            BigInteger n = shift > 0 ? mantissa * PowerOfTen(shift) : mantissa;
            BigInteger d = shift < 0 ? PowerOfTen(-shift) : BigInteger.One;
            bool unchanged = n * _denominator == _numerator * d;
            BigInteger divisor = BigInteger.GreatestCommonDivisor(n, d);
            return new Number(n / divisor, d / divisor, _isExact && unchanged);
        }

        public static Number Parse(string text)
        {
            Number result;
            if (!TryParse(text, out result)) throw new CalculationException(ErrorMessages.InvalidInput);
            return result;
        }

        /// <summary>Liest Zahlen wie "-12.5" oder "1.5E+20" (Dezimaltrennzeichen ist immer der Punkt).</summary>
        public static bool TryParse(string text, out Number result)
        {
            result = null;
            Match match = text == null || text.Length > 1000 ? Match.Empty : NumberPattern.Match(text);
            if (!match.Success) return false;

            string fraction = match.Groups[3].Value;
            string digits = match.Groups[2].Value + fraction;
            if (digits.Length == 0) return false;

            BigInteger numerator = BigInteger.Parse(digits, CultureInfo.InvariantCulture);
            if (match.Groups[1].Length > 0) numerator = -numerator;
            int exponent = -fraction.Length;
            if (match.Groups[4].Success) exponent += int.Parse(match.Groups[4].Value, CultureInfo.InvariantCulture);
            if (Math.Abs(exponent) > 2 * MaxExponent) return false;

            try
            {
                result = exponent >= 0
                    ? Create(numerator * PowerOfTen(exponent), BigInteger.One, true)
                    : Create(numerator, PowerOfTen(-exponent), true);
                return true;
            }
            catch (CalculationException) { return false; }
        }

        /// <summary>Verlustfreie Textform für die gespeicherte History ("~" kennzeichnet gerundete Werte).</summary>
        public string Serialize()
        {
            return (_isExact ? "" : "~") + _numerator.ToString(CultureInfo.InvariantCulture)
                + "/" + _denominator.ToString(CultureInfo.InvariantCulture);
        }

        public static bool TryDeserialize(string text, out Number result)
        {
            result = null;
            if (string.IsNullOrEmpty(text) || text.Length > 3 * MaxExponent) return false;
            bool isExact = text[0] != '~';
            string[] parts = text.TrimStart('~').Split('/');
            BigInteger n, d;
            if (parts.Length != 2
                || !BigInteger.TryParse(parts[0], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n)
                || !BigInteger.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out d)
                || d.Sign <= 0) return false;
            try { result = Create(n, d, isExact); return true; }
            catch (CalculationException) { return false; }
        }

        #endregion

        #region Grundrechenarten

        public static Number operator +(Number a, Number b)
        {
            bool isExact = a._isExact && b._isExact;
            Number sum = Create(a._numerator * b._denominator + b._numerator * a._denominator,
                a._denominator * b._denominator, isExact);
            if (!isExact && !sum.IsZero && !a.IsZero && !b.IsZero
                && sum.GetExponent() < Math.Max(a.GetExponent(), b.GetExponent()) - NoiseDigits) return Zero;
            return sum;
        }

        public static Number operator -(Number a) { return new Number(-a._numerator, a._denominator, a._isExact); }

        public static Number operator -(Number a, Number b) { return a + -b; }

        public static Number operator *(Number a, Number b)
        {
            return Create(a._numerator * b._numerator, a._denominator * b._denominator, a._isExact && b._isExact);
        }

        public static Number operator /(Number a, Number b)
        {
            return Create(a._numerator * b._denominator, a._denominator * b._numerator, a._isExact && b._isExact);
        }

        #endregion

        #region Wurzel und Potenz

        public static Number Sqrt(Number x)
        {
            if (x.IsNegative) throw new CalculationException(ErrorMessages.NegativeRoot);
            if (x.IsZero) return Zero;

            if (x._isExact)
            {
                BigInteger n = IntegerSqrt(x._numerator), d = IntegerSqrt(x._denominator);
                if (n * n == x._numerator && d * d == x._denominator) return Create(n, d, true);
            }

            // Auf gut WorkingDigits Stellen skalieren und die ganzzahlige Wurzel ziehen.
            int shift = WorkingDigits + 10 - x.GetExponent() / 2;
            BigInteger scaled = shift >= 0
                ? x._numerator * PowerOfTen(2 * shift) / x._denominator
                : x._numerator / (x._denominator * PowerOfTen(-2 * shift));
            BigInteger root = IntegerSqrt(scaled);
            return shift >= 0
                ? Approximate(root, PowerOfTen(shift))
                : Approximate(root * PowerOfTen(-shift), BigInteger.One);
        }

        /// <summary>Newton-Verfahren; liefert die abgerundete Wurzel.</summary>
        private static BigInteger IntegerSqrt(BigInteger value)
        {
            if (value.IsZero) return value;
            BigInteger x = BigInteger.One << (value.ToByteArray().Length * 4 + 1); // sicher oberhalb der Wurzel
            while (true)
            {
                BigInteger next = (x + value / x) >> 1;
                if (next >= x) return x;
                x = next;
            }
        }

        public static Number Pow(Number x, Number y)
        {
            if (y.IsZero) return One;
            if (x.IsZero)
            {
                if (y.IsNegative) throw new CalculationException(ErrorMessages.DivideByZero);
                return Zero;
            }
            if (y.IsInteger) return IntegerPow(x, y._numerator);
            if (x.IsNegative) throw new CalculationException(ErrorMessages.FractionalPowerOfNegative);
            return FractionalPow(x, y);
        }

        private static Number IntegerPow(Number x, BigInteger n)
        {
            if (x.IsInteger && BigInteger.Abs(x._numerator).IsOne)
                return x.IsNegative && !n.IsEven ? x : One;
            if (n.Sign < 0) { x = One / x; n = -n; }

            // Binäre Exponentiation. Über- und Unterlauf erkennt Create nach wenigen Schritten.
            Number result = One;
            while (true)
            {
                if (!n.IsEven) result = result * x;
                n >>= 1;
                if (n.IsZero || result.IsZero) return result;
                x = x * x;
                if (x.IsZero) return Zero;
            }
        }

        private static Number FractionalPow(Number x, Number y)
        {
            // x^y = 10^k * e^r mit y*ln(x) = k*ln(10) + r
            BigInteger power = FixedPoint.Ln(x) * y._numerator / y._denominator;
            BigInteger k = power / FixedPoint.Ln10;
            if (k > MaxExponent) throw new CalculationException(ErrorMessages.Overflow);
            if (k < -MaxExponent - 1) return Zero;
            BigInteger mantissa = FixedPoint.Exp(power - k * FixedPoint.Ln10);
            return k.Sign >= 0
                ? Approximate(mantissa * PowerOfTen((int)k), FixedPoint.Scale)
                : Approximate(mantissa, FixedPoint.Scale * PowerOfTen((int)-k));
        }

        /// <summary>Logarithmus und Exponentialfunktion in Festkommadarstellung (Wert × Scale).</summary>
        private static class FixedPoint
        {
            public static readonly BigInteger Scale = PowerOfTen(200);
            private static readonly BigInteger Ln2 = LnSeries(2 * Scale);
            public static readonly BigInteger Ln10 = 3 * Ln2 + LnSeries(Scale * 5 / 4);

            public static BigInteger Ln(Number x)
            {
                int exponent = x.GetExponent();
                BigInteger m = exponent >= 0
                    ? x._numerator * Scale / (x._denominator * PowerOfTen(exponent))
                    : x._numerator * Scale * PowerOfTen(-exponent) / x._denominator;
                int halvings = 0;
                while (m > Scale * 3 / 2) { m >>= 1; halvings++; }
                return LnSeries(m) + halvings * Ln2 + exponent * Ln10;
            }

            /// <summary>ln(m) = 2·artanh((m-1)/(m+1))</summary>
            private static BigInteger LnSeries(BigInteger m)
            {
                BigInteger z = (m - Scale) * Scale / (m + Scale);
                BigInteger square = z * z / Scale, term = z, sum = BigInteger.Zero;
                for (int i = 1; !term.IsZero; i += 2)
                {
                    sum += term / i;
                    term = term * square / Scale;
                }
                return 2 * sum;
            }

            public static BigInteger Exp(BigInteger x)
            {
                // e^x = (e^(x/256))^256: das kleine Argument lässt die Taylorreihe schnell konvergieren.
                const int Squarings = 8;
                x /= 1 << Squarings;
                BigInteger term = Scale, sum = BigInteger.Zero;
                for (int i = 1; !term.IsZero; i++)
                {
                    sum += term;
                    term = term * x / (Scale * i);
                }
                for (int i = 0; i < Squarings; i++) sum = sum * sum / Scale;
                return sum;
            }
        }

        #endregion

        #region Dezimaldarstellung

        /// <summary>
        /// Rundet kaufmännisch auf die gewünschte Anzahl signifikanter Stellen.
        /// Wert ≈ mantissa × 10^(exponent - digits + 1); exponent ist der der ersten Ziffer.
        /// </summary>
        internal void ToScientific(int digits, out BigInteger mantissa, out int exponent)
        {
            if (IsZero) { mantissa = BigInteger.Zero; exponent = 0; return; }
            exponent = GetExponent();
            int shift = digits - 1 - exponent;
            BigInteger n = BigInteger.Abs(_numerator), d = _denominator;
            if (shift >= 0) n *= PowerOfTen(shift); else d *= PowerOfTen(-shift);
            mantissa = (2 * n + d) / (2 * d);
            if (mantissa == PowerOfTen(digits)) { mantissa /= 10; exponent++; }
            if (IsNegative) mantissa = -mantissa;
        }

        /// <summary>Zehnerexponent der ersten signifikanten Ziffer.</summary>
        private int GetExponent()
        {
            BigInteger n = BigInteger.Abs(_numerator);
            int exponent = CountDigits(n) - CountDigits(_denominator);
            bool tooHigh = exponent >= 0
                ? n < _denominator * PowerOfTen(exponent)
                : n * PowerOfTen(-exponent) < _denominator;
            return tooHigh ? exponent - 1 : exponent;
        }

        private static int CountDigits(BigInteger value)
        {
            int digits = (int)Math.Floor(BigInteger.Log10(value)) + 1;
            // Log10 rechnet mit double und kann an Zehnerpotenzen um eins danebenliegen.
            if (value < PowerOfTen(digits - 1)) return digits - 1;
            return value >= PowerOfTen(digits) ? digits + 1 : digits;
        }

        private static BigInteger PowerOfTen(int exponent)
        {
            return BigInteger.Pow(new BigInteger(10), exponent);
        }

        #endregion
    }
}
