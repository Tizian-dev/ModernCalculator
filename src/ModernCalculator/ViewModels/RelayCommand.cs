using System;
using System.Windows.Input;

namespace ModernCalculator.ViewModels
{
    /// <summary>Immer ausführbarer Befehl, der an eine Methode weiterleitet.</summary>
    public sealed class RelayCommand<T> : ICommand
    {
        private readonly Action<T> _execute;

        public RelayCommand(Action<T> execute) { _execute = execute; }

        public event EventHandler CanExecuteChanged { add { } remove { } }

        public bool CanExecute(object parameter) { return true; }

        public void Execute(object parameter) { _execute((T)parameter); }
    }
}
