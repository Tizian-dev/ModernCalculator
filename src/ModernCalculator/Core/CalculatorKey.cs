namespace ModernCalculator.Core
{
    /// <summary>Alle Tasten des Rechners, unabhängig von Maus oder Tastatur.</summary>
    public enum CalculatorKey
    {
        Digit0, Digit1, Digit2, Digit3, Digit4, Digit5, Digit6, Digit7, Digit8, Digit9,
        DecimalPoint, ToggleSign,
        Add, Subtract, Multiply, Divide, Power,
        Percent, Square, SquareRoot, Reciprocal, Pi,
        OpenParenthesis, CloseParenthesis,
        Clear, ClearEntry, Backspace, Equals
    }
}
