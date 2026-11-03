using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace RouteTracker.Util
{
    /// <summary>
    ///  Asks Windows to draw a window's title bar dark or light (Windows 10 1809+ / Windows 11) to match the
    ///  current theme. The title bar is not part of the WPF window, so the theme files cannot style it.
    /// </summary>
    public static class DarkTitleBar
    {
        private const int UseImmersiveDarkModeBefore20H1 = 19;
        private const int UseImmersiveDarkMode = 20;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        /// <summary>Match the window's title bar to the current theme now, or as soon as the window has a handle.</summary>
        public static void Apply(Window window)
        {
            if (new WindowInteropHelper(window).Handle != IntPtr.Zero)
                Set(window);
            else
                window.SourceInitialized += (_, _) => Set(window);
        }

        private static void Set(Window window)
        {
            IntPtr handle = new WindowInteropHelper(window).Handle;
            int on = ThemeManager.IsDark ? 1 : 0;
            if (DwmSetWindowAttribute(handle, UseImmersiveDarkMode, ref on, sizeof(int)) != 0)
                DwmSetWindowAttribute(handle, UseImmersiveDarkModeBefore20H1, ref on, sizeof(int));
        }
    }
}
