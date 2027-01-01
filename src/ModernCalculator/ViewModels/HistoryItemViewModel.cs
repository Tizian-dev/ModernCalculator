using ModernCalculator.Core;

namespace ModernCalculator.ViewModels
{
    /// <summary>Anzeigeform eines History-Eintrags.</summary>
    public sealed class HistoryItemViewModel
    {
        public HistoryItemViewModel(CalculationRecord record) { Record = record; }

        public CalculationRecord Record { get; private set; }
        public string Expression { get { return Record.Expression; } }
        public string Result { get { return NumberFormatter.FormatGrouped(Record.Result); } }
        public string AccessibleName { get { return "Use " + Expression + " = " + Result; } }
    }
}
