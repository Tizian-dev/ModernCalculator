using System;
using System.Windows;
using System.Windows.Controls;

namespace ModernCalculator.Views
{
    /// <summary>Liste der früheren Berechnungen.</summary>
    public partial class HistoryView : UserControl
    {
        public HistoryView() { InitializeComponent(); }

        /// <summary>Wird ausgelöst, sobald ein Eintrag übernommen wurde.</summary>
        public event EventHandler ItemUsed;

        private void OnItemClick(object sender, RoutedEventArgs e)
        {
            EventHandler handler = ItemUsed;
            if (handler != null) handler(this, EventArgs.Empty);
        }
    }
}
