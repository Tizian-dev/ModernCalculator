namespace ModernCalculator.Core
{
    /// <summary>
    /// Ordnet eingegebene Zeichen den Rechnertasten zu. Zeichen statt Tastencodes, damit jedes
    /// Tastaturlayout und der Ziffernblock funktionieren.
    /// </summary>
    public static class KeyboardMap
    {
        public static bool TryGetKey(char c, out CalculatorKey key)
        {
            if (c >= '0' && c <= '9') { key = CalculatorKey.Digit0 + (c - '0'); return true; }
            switch (char.ToLowerInvariant(c))
            {
                case '.':
                case ',': key = CalculatorKey.DecimalPoint; return true;
                case '+': key = CalculatorKey.Add; return true;
                case '-': key = CalculatorKey.Subtract; return true;
                case '*':
                case '×': key = CalculatorKey.Multiply; return true;
                case '/':
                case '÷':
                case ':': key = CalculatorKey.Divide; return true;
                case '^':
                case 'y': key = CalculatorKey.Power; return true;
                case '%': key = CalculatorKey.Percent; return true;
                case '(': key = CalculatorKey.OpenParenthesis; return true;
                case ')': key = CalculatorKey.CloseParenthesis; return true;
                case '=': key = CalculatorKey.Equals; return true;
                case 'p': key = CalculatorKey.Pi; return true;
                case 'q': key = CalculatorKey.Square; return true;
                case 's': key = CalculatorKey.SquareRoot; return true;
                case 'r': key = CalculatorKey.Reciprocal; return true;
                case 'n': key = CalculatorKey.ToggleSign; return true;
                default: key = default(CalculatorKey); return false;
            }
        }
    }
}
