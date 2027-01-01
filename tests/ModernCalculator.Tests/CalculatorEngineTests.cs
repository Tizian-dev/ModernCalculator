using System;
using System.Linq;
using ModernCalculator.Core;

namespace ModernCalculator.Tests
{
    public class CalculatorEngineTests
    {
        private readonly CalculatorEngine _engine = new CalculatorEngine();
        private CalculationRecord _last;

        public CalculatorEngineTests() { _engine.Calculated += r => _last = r; }

        /// <summary>Drückt Tasten. Zeichen: 0-9 . + - * / ^ ( ) % = p(π) r(√) q(x²) i(1/x) n(±) C(Clear) E(CE) &lt;(Backspace)</summary>
        private CalculatorEngineTests Press(string keys)
        {
            foreach (char c in keys.Where(c => c != ' '))
            {
                CalculatorKey key;
                switch (c)
                {
                    case 'r': key = CalculatorKey.SquareRoot; break;
                    case 'q': key = CalculatorKey.Square; break;
                    case 'i': key = CalculatorKey.Reciprocal; break;
                    case 'n': key = CalculatorKey.ToggleSign; break;
                    case 'C': key = CalculatorKey.Clear; break;
                    case 'E': key = CalculatorKey.ClearEntry; break;
                    case '<': key = CalculatorKey.Backspace; break;
                    default: Check.True(KeyboardMap.TryGetKey(c, out key), "unmapped " + c); break;
                }
                _engine.Press(key);
            }
            return this;
        }

        private void Shows(string keys, string display)
        {
            _engine.Press(CalculatorKey.Clear);
            Press(keys);
            if (_engine.DisplayText != display)
                throw new Exception(string.Format("[{0}] expected <{1}> but got <{2}>", keys, display, _engine.DisplayText));
        }
        private void ShowsExpression(string keys, string display, string expression)
        {
            Shows(keys, display);
            if (_engine.ExpressionText != expression)
                throw new Exception(string.Format("[{0}] expected expression <{1}> but got <{2}>", keys, expression, _engine.ExpressionText));
        }
        private void Fails(string keys, string message)
        {
            Shows(keys, message);
            Check.True(_engine.HasError, "no error state for " + keys);
        }
        private void Notices(string keys, string display, string notice)
        {
            Shows(keys, display);
            Check.Equal(notice, _engine.Notice);
            Check.True(!_engine.HasError, "unexpected error");
        }

        [Test] public void StartsWithZero() { Shows("", "0"); Check.Equal("", _engine.ExpressionText); Check.Equal("", _engine.Notice); }
        [Test] public void Basics()
        {
            Shows("12+30=", "42"); Shows("5-8=", "-3"); Shows("6*7=", "42"); Shows("1/8=", "0.125");
            Shows("0.1+0.2=", "0.3"); Shows(".5+.5=", "1"); Shows("1234567", "1,234,567");
        }
        [Test] public void PrecedenceAndParentheses()
        {
            Shows("2+3*4=", "14"); Shows("(2+3)*4=", "20"); Shows("20-4-6=", "10"); Shows("100/10/5=", "2");
            Shows("2^3^2=", "512"); Shows("2*3^2=", "18"); Shows("((2+3)*(4-1))=", "15"); Shows("2*(3+4=", "14");
        }
        [Test] public void ExpressionLine()
        {
            ShowsExpression("5+3", "3", "5 +"); ShowsExpression("5+3=", "8", "5 + 3 =");
            ShowsExpression("(2+3)", "5", "(2 + 3)"); ShowsExpression("9r", "3", "√(9)");
            ShowsExpression("(2+7)r", "3", "√(2 + 7)"); ShowsExpression("5q", "25", "5²");
            ShowsExpression("5nq", "25", "(-5)²"); ShowsExpression("4i", "0.25", "(1/4)");
            ShowsExpression("2*5n=", "-10", "2 × (-5) ="); ShowsExpression("5n^2=", "25", "(-5) ^ 2 =");
            ShowsExpression("2*(3+4=", "14", "2 × (3 + 4) ="); ShowsExpression("5.=", "5", "5 =");
            ShowsExpression("9rn", "-3", "-√(9)"); ShowsExpression("9rnn", "3", "√(9)");
        }
        [Test] public void UnaryFunctions()
        {
            Shows("144r", "12"); Shows("12q", "144"); Shows("8i", "0.125"); Shows("7n", "-7"); Shows("7nn", "7");
            Shows("3+16r=", "7"); Shows("2^10=", "1,024"); Shows("5+3=n", "-8"); Shows("10/4=q", "6.25");
        }
        [Test] public void Percent()
        {
            Shows("50%", "0.5"); Shows("200+10%=", "220"); Shows("200-10%=", "180"); Shows("200*10%=", "20");
            Shows("50/20%=", "250"); Shows("100-20+10%=", "88"); Shows("(200+10%)*2=", "440");
            ShowsExpression("200+10%", "20", "200 + 10%");
        }
        [Test] public void Pi()
        {
            Shows("p", "3.1415926535897932385"); Shows("2*p=", "6.2831853071795864769"); Shows("2p=", "6.2831853071795864769");
            Shows("p-p=", "0");
        }
        [Test] public void ImplicitMultiplication()
        {
            ShowsExpression("2(3+4)=", "14", "2 × (3 + 4) ="); Shows("(1+2)(3+4)=", "21"); Shows("(1+2)4=", "12"); Shows("9r5=", "15");
        }
        [Test] public void OperatorCanBeReplaced() { Shows("5+*3=", "15"); Shows("5*-3=", "2"); Shows("-5+8=", "3"); Shows("2*(-3)=", "-6"); }
        [Test] public void ContinuesWithResult()
        {
            Shows("5+3=*2=", "16"); Shows("5+3=4", "4"); Shows("1/3=*3=", "1"); Shows("5+3=.5", "0.5"); Shows("5+3=(2+1)=", "3");
        }
        [Test] public void RepeatedEqualsRepeatsLastOperation() { Shows("5+3===", "14"); Shows("2*3==", "18"); Shows("5==", "5"); }

        [Test] public void TypingNumbers()
        {
            Shows("007", "7"); Shows("0.050", "0.050"); Shows("5.", "5."); Shows("0n.5", "-0.5"); Shows("5n3", "-53");
        }
        [Test] public void MultipleDecimalPointsAreRejected()
        {
            Notices("1.2.", "1.2", ErrorMessages.DecimalPointExists); Shows("1.2.3", "1.23"); Check.Equal("", _engine.Notice);
        }
        [Test] public void DigitLimit()
        {
            Notices("123456789012345678901", "12,345,678,901,234,567,890", ErrorMessages.TooManyDigits);
            Shows("0.00000000000000000001", "0.00000000000000000001");
        }

        [Test] public void EmptyInputs()
        {
            Notices("=", "0", ErrorMessages.NumberRequired); Notices("r", "0", ErrorMessages.NumberRequired);
            Notices("i", "0", ErrorMessages.NumberRequired); Notices("()", "0", ErrorMessages.NumberRequired);
            Notices("5+=", "5", ErrorMessages.Incomplete); Notices("(*", "0", ErrorMessages.NumberRequired);
            Notices("5)", "5", ErrorMessages.NoOpenParenthesis); Notices("(5+)", "5", ErrorMessages.Incomplete);
            Shows("5+=3=", "8");
        }
        [Test] public void CalculationErrors()
        {
            Fails("5/0=", ErrorMessages.DivideByZero); Fails("0i", ErrorMessages.DivideByZero); Fails("0/0=", ErrorMessages.DivideByZero);
            Fails("9nr", ErrorMessages.NegativeRoot); Fails("8n^.5=", ErrorMessages.FractionalPowerOfNegative);
            Fails("9^9^9=", ErrorMessages.Overflow); Fails("(1/0)", ErrorMessages.DivideByZero);
            Check.Equal("(1 ÷ 0)", _engine.ExpressionText);
        }
        [Test] public void RecoversFromErrors()
        {
            Shows("5/0=7", "7"); Shows("5/0=C", "0"); Shows("5/0=E", "0"); Shows("5/0=<<2=", "2.5");
            Fails("5/0=+", ErrorMessages.DivideByZero); Fails("5/0=r=", ErrorMessages.DivideByZero); Shows("5/0=(2+1)=", "3");
            Check.True(!_engine.HasError, "still in error");
        }

        [Test] public void ClearEntryKeepsExpression()
        {
            Shows("5+3E", "0"); Shows("5+3E4=", "9"); Shows("2*(3+4)E5=", "10"); ShowsExpression("5+3=E", "0", "");
        }
        [Test] public void ClearResetsEverything() { ShowsExpression("5+(3C", "0", ""); Shows("5+3C=", "0"); }
        [Test] public void Backspace()
        {
            Shows("123<", "12"); Shows("1<", "0"); Shows("<", "0"); Shows("1.5<", "1."); Shows("5n<", "0");
            Shows("5+3<<", "5"); Shows("5+3<<2=", "52"); Shows("5+<-3=", "2"); Shows("9r<", "9"); Shows("(2+3)<4)=", "36");
            ShowsExpression("5+3=<", "3", "5 +"); Shows("5+3=<4=", "39"); Shows("2p<", "2"); Shows("(<", "0");
        }

        [Test] public void RaisesCalculatedRecord()
        {
            Press("5+3="); Check.Equal("5 + 3", _last.Expression); Check.Equal("8", NumberFormatter.Format(_last.Result));
        }
        [Test] public void PlainNumbersAndErrorsAreNotRecorded()
        {
            Press("5="); Check.True(_last == null, "recorded plain number");
            Press("5/0="); Check.True(_last == null, "recorded error");
            Press("9r="); Check.Equal("√(9)", _last.Expression);
        }
        [Test] public void RecallRestoresCalculation()
        {
            _engine.Recall(new CalculationRecord("5 + 3", Number.Parse("8"), DateTime.MinValue));
            Check.Equal("8", _engine.DisplayText); Check.Equal("5 + 3 =", _engine.ExpressionText);
            Press("*2="); Check.Equal("16", _engine.DisplayText);
        }
        [Test] public void RecallInsertsResultIntoOpenExpression()
        {
            Press("10-"); _engine.Recall(new CalculationRecord("5 + 3", Number.Parse("8"), DateTime.MinValue));
            Press("="); Check.Equal("2", _engine.DisplayText);
        }
        [Test] public void InsertNumberReplacesCurrentEntry()
        {
            Press("10-3"); _engine.InsertNumber(Number.Parse("4.5")); Press("="); Check.Equal("5.5", _engine.DisplayText);
        }
        [Test] public void LongExpressionsAreLimited()
        {
            Press("1"); for (int i = 0; i < 300; i++) Press("+1");
            Check.Equal(ErrorMessages.ExpressionTooLong, NoticeAfter("+"));
            Press("="); Check.True(!_engine.HasError, "error");
        }
        private string NoticeAfter(string keys) { Press(keys); return _engine.Notice; }

        [Test] public void RandomInputNeverThrows()
        {
            var random = new Random(4711);
            Array keys = Enum.GetValues(typeof(CalculatorKey));
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 60000; i++)
            {
                _engine.Press((CalculatorKey)keys.GetValue(random.Next(keys.Length)));
                string s = _engine.DisplayText + _engine.ExpressionText + _engine.Notice;
                Check.True(_engine.DisplayText.Length > 0, "empty display");
            }
            Check.True(watch.ElapsedMilliseconds < 20000, "too slow: " + watch.ElapsedMilliseconds);
        }
        [Test] public void KeyboardMapCoversRequiredKeys()
        {
            CalculatorKey key;
            foreach (char c in "0123456789+-*/.,=()%^")
                Check.True(KeyboardMap.TryGetKey(c, out key), "missing " + c);
            KeyboardMap.TryGetKey(',', out key); Check.Equal(CalculatorKey.DecimalPoint, key);
            Check.True(!KeyboardMap.TryGetKey('#', out key), "# accepted");
        }
    }
}
