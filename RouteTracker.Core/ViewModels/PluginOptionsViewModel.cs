using System.Windows.Input;
using Route_Plugin_Base;
using RouteTracker.Services;

namespace RouteTracker.ViewModels
{
    /// <summary>One setting of a plugin, as edited in the plugin options window.</summary>
    public sealed class PluginOptionViewModel : ObservableObject
    {
        private readonly PluginOption _option;
        private string _value;

        public PluginOptionViewModel(PluginOption option, IWindowService windows)
        {
            _option = option;
            _value = option.Value;
            BrowseCommand = new RelayCommand(() =>
            {
                string? folder = windows.PickFolder(Value);
                if (folder != null)
                    Value = folder;
            });
        }

        public PluginOption Option => _option;
        public string Label => _option.Label;
        public string Description => _option.Description;
        public bool HasDescription => !string.IsNullOrWhiteSpace(_option.Description);
        public IReadOnlyList<string> Choices => _option.Choices;
        public bool IsChoice => _option.Kind == PluginOptionKind.Choice;
        public bool IsText => _option.Kind == PluginOptionKind.Text;
        public bool IsFolder => _option.Kind == PluginOptionKind.Folder;

        public ICommand BrowseCommand { get; }

        public string Value
        {
            get => _value;
            set => SetProperty(ref _value, value ?? string.Empty);
        }
    }

    /// <summary>The window that shows the settings a plugin offers through <see cref="IPluginBase.Options"/>.</summary>
    public sealed class PluginOptionsViewModel
    {
        private readonly IPluginBase _plugin;

        public PluginOptionsViewModel(IPluginBase plugin, IWindowService windows)
        {
            _plugin = plugin;
            Options = plugin.Options.Select(option => new PluginOptionViewModel(option, windows)).ToList();
        }

        public string Title => $"{_plugin.Name} options";
        public IReadOnlyList<PluginOptionViewModel> Options { get; }
        public bool HasOptions => Options.Count > 0;
        public bool HasNoOptions => !HasOptions;

        /// <summary>Hand the edited values to the plugin. Call it after the user pressed Save.</summary>
        public void Apply()
        {
            foreach (PluginOptionViewModel option in Options)
                option.Option.Value = option.Value;

            lock (_plugin.RouteLock)
                _plugin.ApplyOptions(Options.Select(o => o.Option).ToList());
        }
    }
}
