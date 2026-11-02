using System.Collections.ObjectModel;
using System.Windows.Input;
using Route_Plugin_Base;
using RouteTracker.Managers;
using RouteTracker.Models;
using RouteTracker.Routes;
using RouteTracker.Services;

namespace RouteTracker.ViewModels
{
    /// <summary>The plugin manager window: what is installed, what can be downloaded.</summary>
    public sealed class PluginsViewModel : ObservableObject
    {
        private readonly PluginManager _plugins;
        private readonly LoggingManager _log;
        private readonly IWindowService _windows;
        private readonly Func<IPluginBase, Task<PluginOperationResult>> _uninstall;
        private bool _isBusy;
        private string _statusMessage = "Press Refresh to look for plugins online.";

        public PluginsViewModel(
            PluginManager plugins,
            LoggingManager log,
            IWindowService windows,
            Func<IPluginBase, Task<PluginOperationResult>> uninstall)
        {
            _plugins = plugins;
            _log = log;
            _windows = windows;
            _uninstall = uninstall;

            ReloadInstalled();
            RefreshCommand = new AsyncRelayCommand(RefreshAsync);
            InstallCommand = new RelayCommand<PluginInfo>(info => _ = InstallAsync(info));
            UninstallCommand = new RelayCommand<IPluginBase>(plugin => _ = UninstallAsync(plugin));
            OptionsCommand = new RelayCommand<IPluginBase>(ShowOptions);
        }

        /// <summary>Installed game plugins. Route files opened with "Load Route" are not plugins, so they are not listed.</summary>
        public ObservableCollection<IPluginBase> Installed { get; } = [];
        public ObservableCollection<PluginInfo> Available => _plugins.AvailablePlugins;

        public ICommand RefreshCommand { get; }
        public ICommand InstallCommand { get; }
        public ICommand UninstallCommand { get; }
        public ICommand OptionsCommand { get; }

        public bool IsBusy
        {
            get => _isBusy;
            private set => SetProperty(ref _isBusy, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            private set => SetProperty(ref _statusMessage, value);
        }

        private void ShowOptions(IPluginBase plugin)
        {
            try
            {
                PluginOptionsViewModel options = new(plugin, _windows);
                if (!_windows.ShowPluginOptionsDialog(options))
                    return;

                options.Apply();
                StatusMessage = $"{plugin.Name} options saved.";
            }
            catch (Exception ex)
            {
                _log.Error($"Plugin '{plugin.Name}' failed to show or apply its options.", ex);
                StatusMessage = $"Could not change the options of {plugin.Name}. See the log for details.";
            }
        }

        private void ReloadInstalled()
        {
            Installed.Clear();
            foreach (IPluginBase plugin in _plugins.Plugins.Where(p => p is not FileRoutePlugin))
                Installed.Add(plugin);
        }

        private async Task RefreshAsync()
        {
            IsBusy = true;
            StatusMessage = "Looking for plugins...";
            try
            {
                await _plugins.RefreshAvailablePluginsAsync();
                StatusMessage = Available.Count == 0 ? "No plugins are listed online right now." : $"{Available.Count} plugin(s) available.";
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
            {
                _log.Warning($"Could not fetch the plugin list: {ex.Message}");
                StatusMessage = "Could not reach the plugin list. Check your internet connection.";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task InstallAsync(PluginInfo info)
        {
            IsBusy = true;
            StatusMessage = $"Installing {info.GameName}...";
            try
            {
                PluginOperationResult result = await _plugins.InstallAsync(info);
                StatusMessage = result.Message;
                ReloadInstalled();
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task UninstallAsync(IPluginBase plugin)
        {
            if (!_windows.Confirm("Uninstall plugin", $"Remove {plugin.Name}?"))
                return;

            IsBusy = true;
            try
            {
                StatusMessage = (await _uninstall(plugin)).Message;
                ReloadInstalled();
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}
