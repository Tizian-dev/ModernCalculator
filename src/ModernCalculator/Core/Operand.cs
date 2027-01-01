namespace ModernCalculator.Core
{
    /// <summary>Ein Zahlenwert samt der Schreibweise, die in der Ausdruckszeile erscheint.</summary>
    internal sealed class Operand
    {
        private enum Form { Atomic, Group, Negative, Compound }

        private readonly Form _form;

        private Operand(Number value, string text, Form form, bool isPlainNumber)
        {
            Value = value;
            Text = text;
            _form = form;
            IsPlainNumber = isPlainNumber;
        }

        public Number Value { get; private set; }
        public string Text { get; private set; }
        /// <summary>Wahr bei direkt eingegebenen Zahlen und Ergebnissen, also ohne eigenen Rechenschritt.</summary>
        public bool IsPlainNumber { get; private set; }

        /// <summary>Text mit Klammern, falls er sonst mehrdeutig wäre, z. B. (-5)².</summary>
        public string WrappedText
        {
            get { return _form == Form.Atomic || _form == Form.Group ? Text : "(" + Text + ")"; }
        }

        public string TextInside(bool isFirst) { return _form == Form.Negative && !isFirst ? WrappedText : Text; }

        public static Operand FromNumber(Number value)
        {
            return new Operand(value, NumberFormatter.Format(value), value.IsNegative ? Form.Negative : Form.Atomic, true);
        }

        public static Operand Pi() { return new Operand(Number.Pi, "π", Form.Atomic, false); }

        public static Operand Group(string inner, Number value) { return new Operand(value, "(" + inner + ")", Form.Group, false); }

        public Operand Negate()
        {
            if (_form == Form.Negative)
            {
                string inner = Text.Substring(1);
                return new Operand(-Value, inner, inner[0] == '(' ? Form.Group : Form.Atomic, IsPlainNumber);
            }
            return new Operand(-Value, "-" + WrappedText, Form.Negative, IsPlainNumber);
        }

        // Die Textform wird getrennt vom Wert gebildet, damit sie auch bei Rechenfehlern angezeigt werden kann.
        public string SquareText { get { return WrappedText + "²"; } }
        public string SquareRootText { get { return "√" + (_form == Form.Group ? Text : "(" + Text + ")"); } }
        public string ReciprocalText { get { return "(1/" + WrappedText + ")"; } }
        public string PercentText { get { return WrappedText + "%"; } }

        public Operand Square() { return new Operand(Value * Value, SquareText, Form.Compound, false); }
        public Operand SquareRoot() { return new Operand(Number.Sqrt(Value), SquareRootText, Form.Atomic, false); }
        public Operand Reciprocal() { return new Operand(Number.One / Value, ReciprocalText, Form.Group, false); }
        public Operand Percent(Number baseValue)
        {
            return new Operand(baseValue * Value / Number.Hundred, PercentText, Form.Compound, false);
        }
    }
}
