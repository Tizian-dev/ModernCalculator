using System;
using System.Diagnostics;
using ModernCalculator.Core;

namespace ModernCalculator.Tests
{
    public class NumberTests
    {
        private static Number N(string text) { return Number.Parse(text); }
        private static string F(Number n) { return NumberFormatter.Format(n); }

        [Test] public void DecimalFractionsAreExact() { Check.Equal("0.3", F(N("0.1") + N("0.2"))); }
        [Test] public void SubtractionIsExact() { Check.Equal("0.1", F(N("0.3") - N("0.2"))); }
        [Test] public void OneThirdTimesThreeMinusOneIsZero()
        {
            Check.Equal("0", F(N("1") / N("3") * N("3") - N("1")));
        }
        [Test] public void DivisionShowsTwentyDigits() { Check.Equal("0.33333333333333333333", F(N("1") / N("3"))); }
        [Test] public void RoundingCarriesOver() { Check.Equal("0.66666666666666666667", F(N("2") / N("3"))); }
        [Test] public void DivisionByZeroThrows()
        {
            Check.Equal(ErrorMessages.DivideByZero, Check.Throws<CalculationException>(() => { var x = N("1") / N("0"); }).Message);
        }

        [Test] public void SqrtOfPerfectSquares()
        {
            Check.Equal("12", F(Number.Sqrt(N("144"))));
            Check.Equal("1.5", F(Number.Sqrt(N("2.25"))));
            Check.Equal("0", F(Number.Sqrt(N("0"))));
        }
        [Test] public void SqrtOfTwo() { Check.Equal("1.4142135623730950488", F(Number.Sqrt(N("2")))); }
        [Test] public void SqrtOfTwoSquaredMinusTwoIsZero()
        {
            Number r = Number.Sqrt(N("2"));
            Check.Equal("0", F(r * r - N("2")));
        }
        [Test] public void SqrtOfExtremes()
        {
            Check.Equal("1E+4000", F(Number.Sqrt(N("1E+8000"))));
            Check.Equal("3.162277660168379332E-10", F(Number.Sqrt(N("1E-19"))));
        }
        [Test] public void SqrtOfNegativeThrows()
        {
            Check.Equal(ErrorMessages.NegativeRoot, Check.Throws<CalculationException>(() => Number.Sqrt(N("-1"))).Message);
        }

        [Test] public void IntegerPowers()
        {
            Check.Equal("1024", F(Number.Pow(N("2"), N("10"))));
            Check.Equal("-8", F(Number.Pow(N("-2"), N("3"))));
            Check.Equal("0.125", F(Number.Pow(N("2"), N("-3"))));
            Check.Equal("1", F(Number.Pow(N("5"), N("0"))));
            Check.Equal("1", F(Number.Pow(N("0"), N("0"))));
            Check.Equal("1.2676506002282294015E+30", F(Number.Pow(N("2"), N("100"))));
        }
        [Test] public void FractionalPowers()
        {
            Check.Equal("2", F(Number.Pow(N("8"), N("1") / N("3"))));
            Check.Equal("3", F(Number.Pow(N("9"), N("0.5"))));
            Check.Equal("1.4142135623730950488", F(Number.Pow(N("2"), N("0.5"))));
            Check.Equal("0.5", F(Number.Pow(N("4"), N("-0.5"))));
            Check.Equal("5.6568542494923801952", F(Number.Pow(N("2"), N("2.5"))));
            Check.Equal("22.459157718361045473", F(Number.Pow(Number.Pi, N("2.71828182845904523536028747135266249775724709"))));
        }
        [Test] public void PowerErrors()
        {
            Check.Equal(ErrorMessages.FractionalPowerOfNegative, Check.Throws<CalculationException>(() => Number.Pow(N("-8"), N("0.5"))).Message);
            Check.Equal(ErrorMessages.DivideByZero, Check.Throws<CalculationException>(() => Number.Pow(N("0"), N("-1"))).Message);
            Check.Equal(ErrorMessages.Overflow, Check.Throws<CalculationException>(() => Number.Pow(N("9"), N("387420489"))).Message);
            Check.Equal(ErrorMessages.Overflow, Check.Throws<CalculationException>(() => Number.Pow(N("9.5"), N("99999.5"))).Message);
        }
        [Test] public void TinyPowersUnderflowToZero()
        {
            Check.Equal("0", F(Number.Pow(N("0.5"), N("99999999"))));
            Check.Equal("0", F(Number.Pow(N("0.5"), N("99999999.5"))));
        }
        [Test] public void OneAndMinusOneWithHugeExponents()
        {
            Check.Equal("1", F(Number.Pow(N("1"), N("1E+9000"))));
            Check.Equal("-1", F(Number.Pow(N("-1"), N("99999999999999999999"))));
        }

        [Test] public void PiMatchesMachinFormula()
        {
            // Unabhängige Kontrolle: pi = 16*atan(1/5) - 4*atan(1/239)
            Number pi = N("16") * Atan(5) - N("4") * Atan(239);
            Number diff = Number.Pi - pi;
            Check.Equal("0", F(diff));
            Check.Equal("3.1415926535897932385", F(Number.Pi));
        }
        private static Number Atan(int inverse)
        {
            Number x = N("1") / N(inverse.ToString()), sum = N("0"), term = x;
            for (int i = 1; i < 200; i += 2)
            {
                sum = (i / 2) % 2 == 0 ? sum + term / N(i.ToString()) : sum - term / N(i.ToString());
                term = term * x * x;
            }
            return sum;
        }

        [Test] public void HugeValuesOverflow()
        {
            Number big = N("1E+9999");
            Check.Equal("1E+9999", F(big));
            Check.Throws<CalculationException>(() => { var x = big * big; });
            Check.Throws<CalculationException>(() => { var x = big * N("10"); });
        }
        [Test] public void Formatting()
        {
            Check.Equal("99999999999999999999", F(N("99999999999999999999")));
            Check.Equal("1E+20", F(N("100000000000000000000")));
            Check.Equal("0.0000001", F(N("0.0000001")));
            Check.Equal("1.5E-8", F(N("0.000000015")));
            Check.Equal("-1,234,567.89", NumberFormatter.FormatGrouped(N("-1234567.89")));
            Check.Equal("123", NumberFormatter.FormatGrouped(N("123")));
            Check.Equal("-123", NumberFormatter.FormatGrouped(N("-123")));
        }
        [Test] public void GroupingKeepsTypedText()
        {
            Check.Equal("1,234.", NumberFormatter.Group("1234."));
            Check.Equal("0.5000", NumberFormatter.Group("0.5000"));
            Check.Equal("-0", NumberFormatter.Group("-0"));
        }
        [Test] public void SerializationRoundTripsExactly()
        {
            Number third = N("1") / N("3"), copy;
            Check.True(Number.TryDeserialize(third.Serialize(), out copy), "deserialize failed");
            Check.Equal("0", F(copy * N("3") - N("1")));
            Check.True(Number.TryDeserialize(Number.Pi.Serialize(), out copy), "deserialize failed");
            Check.Equal("0", F(copy - Number.Pi));
        }
        [Test] public void DeserializationRejectsGarbage()
        {
            Number n;
            foreach (string bad in new[] { null, "", "/", "1/0", "1/-2", "abc", "1/2/3", "~" })
                Check.True(!Number.TryDeserialize(bad, out n), "accepted: " + bad);
        }
        [Test] public void TryParseRejectsGarbage()
        {
            Number n;
            foreach (string bad in new[] { null, "", "-", ".", "1..2", "1.2.3", "abc", "1E", "1E+99999", "5-3" })
                Check.True(!Number.TryParse(bad, out n), "accepted: " + bad);
        }
        [Test] public void WorstCasesStayResponsive()
        {
            var watch = Stopwatch.StartNew();
            Number.Pow(N("1.0000000000000000001"), N("9999999999999999999"));
            Number.Pow(N("1.2345678901234567891"), N("9999.123456789"));
            Number.Sqrt(N("1.2345E+9999"));
            Check.True(watch.ElapsedMilliseconds < 1000, "took " + watch.ElapsedMilliseconds + " ms");
        }
    }
}
