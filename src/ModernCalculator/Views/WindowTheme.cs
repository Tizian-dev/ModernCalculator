using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace ModernCalculator.Views
{
    /// <summary>Passt die native Titelleiste an das dunkle Design an. Ältere Windows-Versionen ignorieren unbekannte Werte.</summary>
    internal static class WindowTheme
    {
        private const int UseImmersiveDarkMode = 20;
        private const int UseImmersiveDarkModeBefore20H1 = 19;
        private const int CaptionColor = 35; // ab Windows 11

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        public static void Apply(Window window, Color caption)
        {
            IntPtr handle = new WindowInteropHelper(window).Handle;
            if (Set(handle, UseImmersiveDarkMode, 1) != 0) Set(handle, UseImmersiveDarkModeBefore20H1, 1);
            Set(handle, CaptionColor, caption.R | caption.G << 8 | caption.B << 16);
        }

        private static int Set(IntPtr handle, int attribute, int value)
        {
            return DwmSetWindowAttribute(handle, attribute, ref value, sizeof(int));
        }
    }
}
