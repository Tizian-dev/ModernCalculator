using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows.Input;
using ModernCalculator.Core;
using ModernCalculator.Services;

namespace ModernCalculator.ViewModels
{
    /// <summary>Verbindet Rechenkern und History mit der Oberfläche (ohne Abhängigkeit von WPF-Steuerelementen).</summary>
    public sealed class CalculatorViewModel : INotifyPropertyChanged
    {
        private readonly CalculatorEngine _engine = new CalculatorEngine();
        private readonly HistoryStore _store;
        private string _notice = "";

        public CalculatorViewModel(HistoryStore store)
        {
            _store = store;
            _engine.Calculated += OnCalculated;
            History = new ObservableCollection<HistoryItemViewModel>();
            KeyCommand = new RelayCommand<CalculatorKey>(Press);
            UseHistoryCommand = new RelayCommand<HistoryItemViewModel>(UseHistory);
            ClearHistoryCommand = new RelayCommand<object>(_ => ClearHistory());
            ShowHistory(_store.Load() ?? new List<CalculationRecord>());
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public ICommand KeyCommand { get; private set; }
        public ICommand UseHistoryCommand { get; private set; }
        public ICommand ClearHistoryCommand { get; private set; }

        public ObservableCollection<HistoryItemViewModel> History { get; private set; }
        public bool HasHistory { get { return History.Count > 0; } }

        public string DisplayText { get { return _engine.DisplayText; } }
        public string ExpressionText { get { return _engine.ExpressionText; } }
        public bool HasError { get { return _engine.HasError; } }
        public string Notice { get { return _notice; } }

        /// <summary>Text für die Zwischenablage oder null, wenn gerade ein Fehler angezeigt wird.</summary>
        public string CopyText { get { return _engine.PlainDisplayText; } }

        public void Paste(string text)
        {
            Number value;
            if (!ClipboardNumber.TryParse(text, out value)) { Refresh(ErrorMessages.InvalidPaste); return; }
            _engine.InsertNumber(value);
            Refresh(_engine.Notice);
        }

        private void Press(CalculatorKey key)
        {
            _notice = "";
            _engine.Press(key);
            // Ein Speicherfehler aus OnCalculated soll sichtbar bleiben.
            Refresh(_engine.Notice.Length > 0 ? _engine.Notice : _notice);
        }

        private void UseHistory(HistoryItemViewModel item)
        {
            if (item == null) return;
            _engine.Recall(item.Record);
            Refresh(_engine.Notice);
        }

        private void OnCalculated(CalculationRecord record)
        {
            // Vor dem Ergänzen neu laden, damit mehrere offene Fenster ihre Einträge nicht gegenseitig löschen.
            IEnumerable<CalculationRecord> existing = _store.Load() ?? History.Select(h => h.Record);
            List<CalculationRecord> records = new[] { record }.Concat(existing).Take(HistoryStore.MaxEntries).ToList();
            ShowHistory(records);
            if (!_store.Save(records)) _notice = ErrorMessages.HistoryNotSaved;
        }

        private void ClearHistory()
        {
            ShowHistory(new CalculationRecord[0]);
            Refresh(_store.Save(new CalculationRecord[0]) ? "" : ErrorMessages.HistoryNotSaved);
        }

        private void ShowHistory(IEnumerable<CalculationRecord> records)
        {
            History.Clear();
            foreach (CalculationRecord record in records) History.Add(new HistoryItemViewModel(record));
            Raise("HasHistory");
        }

        private void Refresh(string notice)
        {
            _notice = notice;
            Raise("DisplayText");
            Raise("ExpressionText");
            Raise("HasError");
            Raise("Notice");
        }

        private void Raise(string propertyName)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null) handler(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
