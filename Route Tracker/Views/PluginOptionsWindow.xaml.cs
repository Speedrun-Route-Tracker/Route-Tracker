using System.Windows;
using RouteTracker.Util;

namespace RouteTracker.Views
{
    public partial class PluginOptionsWindow : Window
    {
        public PluginOptionsWindow()
        {
            InitializeComponent();
            DarkTitleBar.Apply(this);
        }

        private void Save_Click(object sender, RoutedEventArgs e) => DialogResult = true;
    }
}
