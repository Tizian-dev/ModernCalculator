namespace ModernCalculator.Core
{
    /// <summary>Liest Zahlen aus fremden Programmen, in englischer oder deutscher Schreibweise.</summary>
    public static class ClipboardNumber
    {
        public static bool TryParse(string text, out Number value)
        {
            value = null;
            if (string.IsNullOrWhiteSpace(text) || text.Length > 200) return false;
            text = text.Trim().Replace("−", "-").Replace(" ", "").Replace("\u00A0", "").Replace('e', 'E');

            int comma = text.LastIndexOf(','), point = text.LastIndexOf('.');
            bool severalCommas = text.IndexOf(',') != comma, severalPoints = text.IndexOf('.') != point;
            if (severalCommas && severalPoints) return false;
            // Das hintere Zeichen ist das Dezimaltrennzeichen; mehrfach vorkommende Zeichen trennen Tausender.
            bool commaIsDecimal = comma > point && !severalCommas;
            if (commaIsDecimal) text = text.Replace(".", "").Replace(',', '.');
            else
            {
                text = text.Replace(",", "");
                if (severalPoints) text = text.Replace(".", "");
            }
            return Number.TryParse(text, out value);
        }
    }
}
