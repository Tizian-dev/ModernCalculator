using System;

namespace ModernCalculator.Core
{
    /// <summary>Eine abgeschlossene Berechnung.</summary>
    public sealed class CalculationRecord
    {
        public CalculationRecord(string expression, Number result, DateTime time)
        {
            Expression = expression;
            Result = result;
            Time = time;
        }

        public string Expression { get; private set; }
        public Number Result { get; private set; }
        public DateTime Time { get; private set; }
    }
}
