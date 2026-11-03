using RouteTracker.Models;
using RouteTracker.ViewModels;

namespace RouteTracker.Services
{
    /// <summary>
    ///  Everything the view models need from the UI toolkit, so they do not depend on WPF themselves.
    /// </summary>
    public interface IWindowService
    {
        /// <summary>Show the settings dialog. Returns true when the user pressed Save.</summary>
        bool ShowSettingsDialog(SettingsViewModel viewModel);

        void ShowPluginsDialog(PluginsViewModel viewModel);

        /// <summary>Show the settings a plugin offers. Returns true when the user pressed Save.</summary>
        bool ShowPluginOptionsDialog(PluginOptionsViewModel viewModel);

        /// <summary>Ask the user for a folder. Returns null when they cancel.</summary>
        string? PickFolder(string? initialFolder);
        /// <summary>Open the game stats window, or bring it to the front when it is already open.</summary>
        void ShowGameStats(GameStatsViewModel viewModel);

        /// <summary>Open the route stats window, or bring it to the front when it is already open.</summary>
        void ShowRouteStats(RouteStatsViewModel viewModel);

        bool IsGameStatsOpen { get; }
        bool IsRouteStatsOpen { get; }
        void CloseGameStats();
        void CloseRouteStats();

        /// <summary>Raised whenever a stats window is opened or closed (also when the user closes it with the X button).</summary>
        event EventHandler? StatsWindowsChanged;

        /// <summary>Switch every window to the given color theme.</summary>
        void ApplyTheme(AppTheme theme);

        /// <summary>Ask the user for a route file (TSV/CSV). Returns null when they cancel.</summary>
        string? PickRouteFile();

        bool Confirm(string title, string message);
        void ShowMessage(string title, string message);

        void OpenFolder(string path);
        void OpenUrl(string url);
    }
}
