using System.Windows;
using System.Windows.Threading;
using RouteTracker.Managers;
using RouteTracker.Services;
using RouteTracker.ViewModels;
using RouteTracker.Views;

namespace RouteTracker
{
    /// <summary>Composition root: creates the managers and view models and wires them together.</summary>
    public partial class App : Application
    {
        private LoggingManager? _log;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            _log = new LoggingManager();
            DispatcherUnhandledException += OnUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += (_, args) =>
                _log.Error("Fatal error", args.ExceptionObject as Exception);

            SettingsManager settings = new(_log);
            settings.Load();
            Util.ThemeManager.Apply(settings.Settings.Theme);

            WindowService windows = new();
            MainViewModel viewModel = new(
                settings,
                new PluginManager(_log),
                _log,
                new SearchHistoryManager(_log),
                new ProgressManager(_log),
                new UpdateManager(_log),
                windows,
                new DispatcherSynchronizationContext(Dispatcher));

            Views.MainWindow window = new(viewModel, _log);
            MainWindow = window;
            window.Show();
        }

        private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            _log?.Error("Unhandled exception", e.Exception);
            MessageDialog.Show(null, "Route Tracker", $"Something went wrong:\n\n{e.Exception.Message}\n\nDetails were written to the log.", confirm: false);
            e.Handled = true;
        }
    }
}
