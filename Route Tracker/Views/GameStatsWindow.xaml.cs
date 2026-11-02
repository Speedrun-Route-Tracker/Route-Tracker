using System.Windows;
using RouteTracker.Util;

namespace RouteTracker.Views
{
    public partial class GameStatsWindow : Window
    {
        public GameStatsWindow()
        {
            InitializeComponent();
            DarkTitleBar.Apply(this);
        }
    }
}
