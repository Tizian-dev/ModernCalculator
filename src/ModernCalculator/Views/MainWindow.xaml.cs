using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using ModernCalculator.Core;
using ModernCalculator.ViewModels;

namespace ModernCalculator.Views
{
    /// <summary>Hauptfenster: Tastatureingaben, Zwischenablage und Anordnung der History.</summary>
    public partial class MainWindow : Window
    {
        private const double SidebarMinWindowWidth = 620;
        private const double SidebarWidth = 280;

        private readonly TranslateTransform _historyOffset = new TranslateTransform();
        private bool _isWide;
        private bool _showSidebar = true;
        private bool _showOverlay;

        public MainWindow()
        {
            InitializeComponent();
            HistoryPanel.RenderTransform = _historyOffset;
            SourceInitialized += (s, e) => WindowTheme.Apply(this, (Color)FindResource("WindowColor"));
            Loaded += (s, e) => { Focus(); UpdateHistoryLayout(); };
            SizeChanged += (s, e) => OnWidthChanged();
            PreviewKeyDown += OnPreviewKeyDown;
            PreviewTextInput += OnPreviewTextInput;
        }

        private CalculatorViewModel ViewModel { get { return (CalculatorViewModel)DataContext; } }

        #region Tastatur

        private void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (Keyboard.Modifiers == ModifierKeys.Control)
            {
                switch (e.Key)
                {
                    case Key.C: CopyResult(); break;
                    case Key.V: PasteNumber(); break;
                    case Key.H: ToggleHistory(); break;
                    default: return;
                }
                e.Handled = true;
                return;
            }

            // Vor den Schaltflächen abfangen, damit Enter immer rechnet und nie die fokussierte Taste auslöst.
            switch (e.Key)
            {
                case Key.Enter: if (!e.IsRepeat) Press(CalculatorKey.Equals); break;
                case Key.Escape: Press(CalculatorKey.Clear); break;
                case Key.Back: Press(CalculatorKey.Backspace); break;
                case Key.Delete: Press(CalculatorKey.ClearEntry); break;
                default: return;
            }
            e.Handled = true;
        }

        private void OnPreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            // Tottasten wie "^" liefern mehrere Zeichen auf einmal.
            foreach (char c in e.Text)
            {
                CalculatorKey key;
                if (!KeyboardMap.TryGetKey(c, out key)) continue;
                Press(key);
                e.Handled = true;
            }
        }

        private void Press(CalculatorKey key) { ViewModel.KeyCommand.Execute(key); }

        #endregion

        #region Zwischenablage

        private void CopyResult()
        {
            string text = ViewModel.CopyText;
            if (text == null) return;
            // Ein anderes Programm kann die Zwischenablage gerade blockieren.
            try { Clipboard.SetDataObject(text, true); }
            catch (ExternalException) { }
        }

        private void PasteNumber()
        {
            string text = null;
            try { text = Clipboard.GetText(); }
            catch (ExternalException) { }
            ViewModel.Paste(text);
        }

        #endregion

        #region History-Bereich

        private bool IsHistoryVisible { get { return _isWide ? _showSidebar : _showOverlay; } }

        private void OnHistoryToggleClick(object sender, RoutedEventArgs e) { ToggleHistory(); }

        private void ToggleHistory()
        {
            if (_isWide) _showSidebar = !_showSidebar; else _showOverlay = !_showOverlay;
            UpdateHistoryLayout();
            if (IsHistoryVisible) AnimateHistory();
        }

        private void OnHistoryItemUsed(object sender, EventArgs e)
        {
            if (_isWide) return;
            _showOverlay = false;
            UpdateHistoryLayout();
        }

        private void OnWidthChanged()
        {
            bool isWide = ActualWidth >= SidebarMinWindowWidth;
            if (isWide == _isWide) return;
            _isWide = isWide;
            _showOverlay = false;
            UpdateHistoryLayout();
        }

        private void UpdateHistoryLayout()
        {
            bool sidebar = _isWide && _showSidebar;
            bool overlay = !_isWide && _showOverlay;
            // Der Fokus darf nicht in einem ausgeblendeten Bereich bleiben, sonst reagiert die Tastatur nicht mehr.
            if (HistoryPanel.IsKeyboardFocusWithin && !IsHistoryVisible) Focus();

            SidebarColumn.Width = new GridLength(sidebar ? SidebarWidth : 0);
            Grid.SetColumn(HistoryPanel, sidebar ? 1 : 0);
            Grid.SetRow(HistoryPanel, sidebar ? 0 : 2);
            Grid.SetRowSpan(HistoryPanel, sidebar ? 3 : 1);
            HistoryPanel.Margin = sidebar ? new Thickness(10, 0, 0, 2) : new Thickness(2);
            HistoryPanel.Visibility = sidebar || overlay ? Visibility.Visible : Visibility.Collapsed;
            Keypad.Visibility = overlay ? Visibility.Hidden : Visibility.Visible;
        }

        private void AnimateHistory()
        {
            var duration = TimeSpan.FromMilliseconds(180);
            var easing = new CubicEase { EasingMode = EasingMode.EaseOut };
            HistoryPanel.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, duration));
            _historyOffset.BeginAnimation(_isWide ? TranslateTransform.XProperty : TranslateTransform.YProperty,
                new DoubleAnimation(24, 0, duration) { EasingFunction = easing });
        }

        #endregion

        /// <summary>Hält bei langen Ausdrücken das Ende im Blick.</summary>
        private void OnExpressionUpdated(object sender, DataTransferEventArgs e)
        {
            ExpressionScroller.UpdateLayout();
            ExpressionScroller.ScrollToRightEnd();
        }
    }
}
