using System.Windows;
using RouteTracker.Util;

namespace RouteTracker.Views
{
    public partial class PluginsWindow : Window
    {
        public PluginsWindow()
        {
            InitializeComponent();
            DarkTitleBar.Apply(this);
        }
    }
}
