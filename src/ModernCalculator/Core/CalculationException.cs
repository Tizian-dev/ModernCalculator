using System;

namespace ModernCalculator.Core
{
    /// <summary>Erwarteter Rechenfehler, dessen Meldung direkt angezeigt werden kann.</summary>
    public sealed class CalculationException : Exception
    {
        public CalculationException(string message) : base(message) { }
    }
}
