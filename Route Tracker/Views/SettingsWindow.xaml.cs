using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using RouteTracker.Util;
using RouteTracker.ViewModels;

namespace RouteTracker.Views
{
    public partial class SettingsWindow : Window
    {
        public SettingsWindow()
        {
            InitializeComponent();
            DarkTitleBar.Apply(this);
        }

        private void Save_Click(object sender, RoutedEventArgs e) => DialogResult = true;

        /// <summary>Records the pressed key combination instead of typing text.</summary>
        private void HotkeyBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (sender is not TextBox { DataContext: HotkeyBindingViewModel binding })
                return;

            Key key = e.Key == Key.System ? e.SystemKey : e.Key;

            if (key == Key.Tab)
                return; // keep keyboard navigation working

            e.Handled = true;

            if (HotkeyGesture.IsModifierKey(key))
                return; // wait for the real key

            if (key is Key.Back or Key.Delete && Keyboard.Modifiers == ModifierKeys.None)
                binding.Gesture = string.Empty;
            else
                binding.Gesture = HotkeyGesture.Format(Keyboard.Modifiers, key);
        }
    }
}
