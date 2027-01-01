using System;
using System.Windows;
using System.Windows.Controls;

namespace ModernCalculator.Views
{
    /// <summary>Tastenfeld; die Beschriftung wächst mit der Tastengröße.</summary>
    public partial class KeypadView : UserControl
    {
        public KeypadView()
        {
            InitializeComponent();
            SizeChanged += OnSizeChanged;
        }

        private void OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            double key = Math.Min(e.NewSize.Height / Keys.Rows, e.NewSize.Width / Keys.Columns);
            Resources["DigitFontSize"] = Math.Max(16, Math.Min(34, key * 0.36));
            Resources["FunctionFontSize"] = Math.Max(13, Math.Min(26, key * 0.28));
        }
    }
}
