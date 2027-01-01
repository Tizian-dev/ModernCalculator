namespace ModernCalculator.Core
{
    /// <summary>Alle Meldungen für den Benutzer (Oberflächensprache: Englisch).</summary>
    public static class ErrorMessages
    {
        // Rechenfehler: werden anstelle des Ergebnisses angezeigt.
        public const string DivideByZero = "Cannot divide by zero";
        public const string NegativeRoot = "Cannot take the square root of a negative number";
        public const string FractionalPowerOfNegative = "Cannot raise a negative number to a fractional power";
        public const string Overflow = "Number is too large";
        public const string InvalidInput = "Invalid input";

        // Hinweise: die bisherige Eingabe bleibt erhalten.
        public const string NumberRequired = "Enter a number first";
        public const string Incomplete = "Expression is incomplete";
        public const string NoOpenParenthesis = "No matching opening parenthesis";
        public const string DecimalPointExists = "Only one decimal point is allowed";
        public const string TooManyDigits = "Maximum number of digits reached";
        public const string ExpressionTooLong = "Expression is too long";
        public const string InvalidPaste = "Clipboard does not contain a valid number";
        public const string HistoryNotSaved = "History could not be saved";
    }
}
