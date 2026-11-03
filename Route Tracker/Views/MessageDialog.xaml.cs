using System.Windows;
using RouteTracker.Util;

namespace RouteTracker.Views
{
    /// <summary>A dark replacement for the system message box (which cannot be themed).</summary>
    public partial class MessageDialog : Window
    {
        private MessageDialog(string title, string message, bool confirm)
        {
            InitializeComponent();
            DarkTitleBar.Apply(this);

            Title = title;
            MessageText.Text = message;

            if (confirm)
            {
                YesButton.Content = "Yes";
            }
            else
            {
                YesButton.Content = "OK";
                NoButton.Visibility = Visibility.Collapsed;
            }
        }

        private void Yes_Click(object sender, RoutedEventArgs e) => DialogResult = true;

        /// <summary>Shows the dialog. Returns true when the user pressed Yes/OK.</summary>
        public static bool Show(Window? owner, string title, string message, bool confirm)
        {
            MessageDialog dialog = new(title, message, confirm);
            if (owner is { IsLoaded: true })
                dialog.Owner = owner;
            else
                dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;

            return dialog.ShowDialog() == true;
        }
    }
}
