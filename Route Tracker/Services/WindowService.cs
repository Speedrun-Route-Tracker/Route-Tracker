using System.Diagnostics;
using System.IO;
using System.Windows;
using RouteTracker.Models;
using RouteTracker.Util;
using RouteTracker.ViewModels;
using RouteTracker.Views;

namespace RouteTracker.Services
{
    /// <summary>Opens the app's dialogs and windows on behalf of the view models.</summary>
    public sealed class WindowService : IWindowService
    {
        private GameStatsWindow? _gameStats;
        private RouteStatsWindow? _routeStats;

        private static Window? Owner => Application.Current?.MainWindow;

        public event EventHandler? StatsWindowsChanged;

        public bool IsGameStatsOpen => _gameStats != null;
        public bool IsRouteStatsOpen => _routeStats != null;

        public bool ShowSettingsDialog(SettingsViewModel viewModel)
            => new SettingsWindow { DataContext = viewModel, Owner = Owner }.ShowDialog() == true;

        public void ShowPluginsDialog(PluginsViewModel viewModel)
            => new PluginsWindow { DataContext = viewModel, Owner = Owner }.ShowDialog();

        public bool ShowPluginOptionsDialog(PluginOptionsViewModel viewModel)
            => new PluginOptionsWindow { DataContext = viewModel, Owner = Owner }.ShowDialog() == true;

        public string? PickFolder(string? initialFolder)
        {
            Microsoft.Win32.OpenFolderDialog dialog = new() { Title = "Choose a folder" };
            if (!string.IsNullOrWhiteSpace(initialFolder) && Directory.Exists(initialFolder))
                dialog.InitialDirectory = initialFolder;

            return dialog.ShowDialog(Owner) == true ? dialog.FolderName : null;
        }

        public void ShowGameStats(GameStatsViewModel viewModel)
        {
            if (_gameStats != null)
            {
                _gameStats.Activate();
                return;
            }

            _gameStats = new GameStatsWindow { DataContext = viewModel, Owner = Owner };
            _gameStats.Closed += (_, _) =>
            {
                _gameStats = null;
                StatsWindowsChanged?.Invoke(this, EventArgs.Empty);
            };
            _gameStats.Show();
            StatsWindowsChanged?.Invoke(this, EventArgs.Empty);
        }

        public void ShowRouteStats(RouteStatsViewModel viewModel)
        {
            if (_routeStats != null)
            {
                _routeStats.Activate();
                return;
            }

            _routeStats = new RouteStatsWindow { DataContext = viewModel, Owner = Owner };
            _routeStats.Closed += (_, _) =>
            {
                _routeStats = null;
                StatsWindowsChanged?.Invoke(this, EventArgs.Empty);
            };
            _routeStats.Show();
            StatsWindowsChanged?.Invoke(this, EventArgs.Empty);
        }

        public void CloseGameStats() => _gameStats?.Close();

        public void CloseRouteStats() => _routeStats?.Close();

        public void ApplyTheme(AppTheme theme) => ThemeManager.Apply(theme);

        public string? PickRouteFile()
        {
            Microsoft.Win32.OpenFileDialog dialog = new()
            {
                Title = "Open route file",
                Filter = "Route files (*.tsv;*.csv;*.txt)|*.tsv;*.csv;*.txt|All files (*.*)|*.*"
            };

            return dialog.ShowDialog(Owner) == true ? dialog.FileName : null;
        }

        public bool Confirm(string title, string message) => MessageDialog.Show(Owner, title, message, confirm: true);

        public void ShowMessage(string title, string message) => MessageDialog.Show(Owner, title, message, confirm: false);

        public void OpenFolder(string path)
        {
            Directory.CreateDirectory(path);
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }

        public void OpenUrl(string url)
            => Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
    }
}
