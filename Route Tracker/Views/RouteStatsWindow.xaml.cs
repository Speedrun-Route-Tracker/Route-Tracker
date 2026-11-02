using System.Windows;
using RouteTracker.Util;

namespace RouteTracker.Views
{
    public partial class RouteStatsWindow : Window
    {
        public RouteStatsWindow()
        {
            InitializeComponent();
            DarkTitleBar.Apply(this);
        }
    }
}
