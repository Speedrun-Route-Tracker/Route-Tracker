using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using RouteTracker.Models;
using RouteTracker.ViewModels;

namespace RouteTracker.Util
{
    /// <summary>
    ///  Runs hotkey actions. Local hotkeys only work while the window has focus; global hotkeys are registered
    ///  with Windows and work while a game is in the foreground.
    /// </summary>
    public sealed class HotkeyService : IDisposable
    {
        private const int WM_HOTKEY = 0x0312;
        private const uint MOD_NOREPEAT = 0x4000;

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private readonly Window _window;
        private readonly MainViewModel _viewModel;
        private readonly Action<string> _log;
        private readonly Dictionary<int, HotkeyAction> _registered = [];
        private readonly Dictionary<(ModifierKeys, Key), HotkeyAction> _local = [];
        private HwndSource? _source;

        public HotkeyService(Window window, MainViewModel viewModel, Action<string> log)
        {
            _window = window;
            _viewModel = viewModel;
            _log = log;

            _window.PreviewKeyDown += OnPreviewKeyDown;
            _viewModel.HotkeysChanged += (_, _) => Reload();
        }

        /// <summary>Call once the window has a handle (SourceInitialized or later).</summary>
        public void Attach()
        {
            _source = HwndSource.FromHwnd(new WindowInteropHelper(_window).Handle);
            _source?.AddHook(WndProc);
            Reload();
        }

        /// <summary>Re-read the bindings from the settings and register them.</summary>
        public void Reload()
        {
            UnregisterAll();
            _local.Clear();

            HotkeySettings settings = _viewModel.Hotkeys;
            if (!settings.Enabled)
                return;

            IntPtr handle = new WindowInteropHelper(_window).Handle;
            int id = 1;

            foreach (HotkeyAction action in Enum.GetValues<HotkeyAction>())
            {
                if (!HotkeyGesture.TryParse(settings.GetBinding(action), out ModifierKeys modifiers, out Key key))
                    continue;

                if (!settings.Global)
                {
                    _local[(modifiers, key)] = action;
                    continue;
                }

                // WPF's ModifierKeys values are the same numbers as Win32's MOD_ALT/CONTROL/SHIFT/WIN.
                uint virtualKey = (uint)KeyInterop.VirtualKeyFromKey(key);
                if (RegisterHotKey(handle, id, (uint)modifiers | MOD_NOREPEAT, virtualKey))
                    _registered[id++] = action;
                else
                    _log($"Could not register the global hotkey {HotkeyGesture.Format(modifiers, key)} for {action}. Another program may be using it.");
            }
        }

        private void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (_local.Count == 0)
                return;

            Key key = e.Key == Key.System ? e.SystemKey : e.Key;
            ModifierKeys modifiers = Keyboard.Modifiers;

            // Plain keys must not fire while the user is typing in the search box (Escape is still allowed).
            if (e.OriginalSource is TextBox && modifiers == ModifierKeys.None && key != Key.Escape)
                return;

            if (_local.TryGetValue((modifiers, key), out HotkeyAction action))
            {
                _viewModel.ExecuteHotkey(action);
                e.Handled = true;
            }
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_HOTKEY && _registered.TryGetValue(wParam.ToInt32(), out HotkeyAction action))
            {
                _viewModel.ExecuteHotkey(action);
                handled = true;
            }

            return IntPtr.Zero;
        }

        private void UnregisterAll()
        {
            IntPtr handle = new WindowInteropHelper(_window).Handle;
            foreach (int id in _registered.Keys)
                UnregisterHotKey(handle, id);
            _registered.Clear();
        }

        public void Dispose()
        {
            UnregisterAll();
            _source?.RemoveHook(WndProc);
            _window.PreviewKeyDown -= OnPreviewKeyDown;
        }
    }
}
