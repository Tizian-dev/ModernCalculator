using System.Windows;
using System.Windows.Threading;
using ModernCalculator.Services;
using ModernCalculator.ViewModels;
using ModernCalculator.Views;

namespace ModernCalculator
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            DispatcherUnhandledException += OnUnhandledException;

            // Optional kann ein anderer Speicherort für die History übergeben werden (z. B. für Tests).
            string historyPath = e.Args.Length == 2 && e.Args[0] == "--history" ? e.Args[1] : HistoryStore.DefaultPath;
            new MainWindow { DataContext = new CalculatorViewModel(new HistoryStore(historyPath)) }.Show();
        }

        /// <summary>Letztes Sicherheitsnetz: meldet unerwartete Fehler, statt das Programm zu beenden.</summary>
        private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            e.Handled = true;
            MessageBox.Show("Something unexpected went wrong:\n\n" + e.Exception.Message, "Calculator",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            if (MainWindow == null || !MainWindow.IsLoaded) Shutdown(1);
        }
    }
}
