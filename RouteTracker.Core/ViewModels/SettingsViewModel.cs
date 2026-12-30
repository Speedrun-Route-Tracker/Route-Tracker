using System.Collections.ObjectModel;
using System.Windows.Input;
using RouteTracker.Models;

namespace RouteTracker.ViewModels
{
    public sealed record SortModeOption(SortMode Mode, string Label);

    public sealed record ThemeOption(AppTheme Theme, string Label);

    public sealed record LayoutPresetOption(LayoutPreset Preset, string Label);

    public sealed record TextSizeOption(TextSize Size, string Label);

    /// <summary>One row in the hotkey list: an action and the key combination assigned to it.</summary>
    public sealed class HotkeyBindingViewModel : ObservableObject
    {
        private string _gesture;

        public HotkeyBindingViewModel(HotkeyAction action, string displayName, string gesture)
        {
            Action = action;
            DisplayName = displayName;
            _gesture = gesture;
            ClearCommand = new RelayCommand(() => Gesture = string.Empty);
        }

        public HotkeyAction Action { get; }
        public string DisplayName { get; }
        public ICommand ClearCommand { get; }

        /// <summary>Key combination like "Ctrl+Shift+C", or empty when unassigned.</summary>
        public string Gesture
        {
            get => _gesture;
            set => SetProperty(ref _gesture, value);
        }
    }

    /// <summary>
    ///  Edits a copy of the settings. Nothing is changed until <see cref="ApplyTo"/> is called, so cancelling the dialog is free.
    /// </summary>
    public sealed class SettingsViewModel : ObservableObject
    {
        private static readonly Dictionary<HotkeyAction, string> ActionNames = new()
        {
            [HotkeyAction.CompleteEntry] = "Complete entry",
            [HotkeyAction.SkipEntry] = "Skip entry",
            [HotkeyAction.UndoEntry] = "Undo entry",
            [HotkeyAction.ClearFilters] = "Clear filters",
            [HotkeyAction.ShowGameStats] = "Show game stats",
            [HotkeyAction.ShowRouteStats] = "Show route stats",
            [HotkeyAction.ToggleAlwaysOnTop] = "Toggle always on top",
            [HotkeyAction.NextSortMode] = "Next sorting mode",
            [HotkeyAction.OpenPlugins] = "Open plugins window",
            [HotkeyAction.LoadRoute] = "Load route file"
        };

        private bool _checkForUpdatesOnStartup;
        private bool _alwaysOnTop;
        private SortMode _sortMode;
        private AppTheme _theme;
        private LayoutPreset _layoutPreset;
        private bool _showToolbar, _showSearchAndFilter, _showSummary, _showProgressBar, _showStatusBar;
        private bool _showType, _showCheckboxes, _stackSummary, _slimWindow;
        private TextSize _textSize;
        private bool _loadingPreset;
        private readonly LayoutSettings? _customLayout;
        private bool _customPicked;
        private readonly Action<AppTheme>? _previewTheme;
        private bool _hotkeysEnabled;
        private bool _globalHotkeys;
        private bool _useSelectedEntry;

        /// <param name="previewTheme">Called when the theme combo box changes so the user sees the theme before saving.</param>
        public SettingsViewModel(AppSettings settings, Action resetProgress, Action openLogsFolder, Action<AppTheme>? previewTheme = null)
        {
            _checkForUpdatesOnStartup = settings.CheckForUpdatesOnStartup;
            _alwaysOnTop = settings.AlwaysOnTop;
            _sortMode = settings.SortMode;
            _theme = settings.Theme;
            _previewTheme = previewTheme;
            LoadLayout(settings.Layout);
            _customLayout = settings.Layout.Preset == LayoutPreset.Custom ? settings.Layout : settings.CustomLayout;
            _hotkeysEnabled = settings.Hotkeys.Enabled;
            _globalHotkeys = settings.Hotkeys.Global;
            _useSelectedEntry = settings.Hotkeys.UseSelectedEntry;

            foreach (HotkeyAction action in Enum.GetValues<HotkeyAction>())
                Bindings.Add(new HotkeyBindingViewModel(action, ActionNames[action], settings.Hotkeys.GetBinding(action)));

            ResetProgressCommand = new RelayCommand(resetProgress);
            OpenLogsFolderCommand = new RelayCommand(openLogsFolder);
        }

        public IReadOnlyList<SortModeOption> SortModeOptions { get; } =
        [
            new(SortMode.CompletedAtTop, "Completed at top"),
            new(SortMode.CompletedAtBottom, "Completed at bottom"),
            new(SortMode.HideCompleted, "Hide completed")
        ];

        public IReadOnlyList<ThemeOption> ThemeOptions { get; } =
        [
            new(AppTheme.Dark, "Dark"),
            new(AppTheme.Light, "Light"),
            new(AppTheme.Midnight, "Midnight")
        ];

        public IReadOnlyList<LayoutPresetOption> LayoutPresetOptions { get; } =
        [
            new(LayoutPreset.Normal, "Normal (type column hidden)"),
            new(LayoutPreset.Compact, "Compact (no search or filter)"),
            new(LayoutPreset.Mini, "Mini (summary and list only)"),
            new(LayoutPreset.Overlay, "Overlay (narrow strip)"),
            new(LayoutPreset.Custom, "Custom (choose below)")
        ];

        public IReadOnlyList<TextSizeOption> TextSizeOptions { get; } =
        [
            new(TextSize.Small, "Small"),
            new(TextSize.Normal, "Normal"),
            new(TextSize.Large, "Large")
        ];

        public ObservableCollection<HotkeyBindingViewModel> Bindings { get; } = [];

        public ICommand ResetProgressCommand { get; }
        public ICommand OpenLogsFolderCommand { get; }

        public bool CheckForUpdatesOnStartup
        {
            get => _checkForUpdatesOnStartup;
            set => SetProperty(ref _checkForUpdatesOnStartup, value);
        }

        public bool AlwaysOnTop
        {
            get => _alwaysOnTop;
            set => SetProperty(ref _alwaysOnTop, value);
        }

        public SortMode SortMode
        {
            get => _sortMode;
            set => SetProperty(ref _sortMode, value);
        }

        public AppTheme Theme
        {
            get => _theme;
            set
            {
                if (SetProperty(ref _theme, value))
                    _previewTheme?.Invoke(value);
            }
        }

        #region Layout

        /// <summary>Picking a ready-made layout fills in the options below; changing any option switches this to Custom.</summary>
        public LayoutPreset LayoutPreset
        {
            get => _layoutPreset;
            set
            {
                if (!SetProperty(ref _layoutPreset, value))
                    return;
                _customPicked = value == LayoutPreset.Custom && _customLayout != null;
                if (value != LayoutPreset.Custom)
                    LoadLayout(LayoutSettings.ForPreset(value));
                else if (_customLayout != null)
                    LoadLayout(_customLayout);
            }
        }

        public bool ShowToolbar { get => _showToolbar; set => SetLayoutOption(ref _showToolbar, value); }
        public bool ShowSearchAndFilter { get => _showSearchAndFilter; set => SetLayoutOption(ref _showSearchAndFilter, value); }
        public bool ShowSummary { get => _showSummary; set => SetLayoutOption(ref _showSummary, value); }
        public bool ShowProgressBar { get => _showProgressBar; set => SetLayoutOption(ref _showProgressBar, value); }
        public bool ShowStatusBar { get => _showStatusBar; set => SetLayoutOption(ref _showStatusBar, value); }
        public bool ShowType { get => _showType; set => SetLayoutOption(ref _showType, value); }
        public bool ShowCheckboxes { get => _showCheckboxes; set => SetLayoutOption(ref _showCheckboxes, value); }
        public bool StackSummary { get => _stackSummary; set => SetLayoutOption(ref _stackSummary, value); }
        public bool SlimWindow { get => _slimWindow; set => SetLayoutOption(ref _slimWindow, value); }

        public TextSize TextSize
        {
            get => _textSize;
            set => SetLayoutOption(ref _textSize, value);
        }

        private void SetLayoutOption<T>(ref T field, T value, [System.Runtime.CompilerServices.CallerMemberName] string? name = null)
        {
            if (!SetProperty(ref field, value, name) || _loadingPreset)
                return;

            // Any manual change means the layout is no longer one of the ready-made ones.
            if (_layoutPreset != LayoutPreset.Custom)
            {
                _layoutPreset = LayoutPreset.Custom;
                OnPropertyChanged(nameof(LayoutPreset));
            }
        }

        private void LoadLayout(LayoutSettings layout)
        {
            _loadingPreset = true;
            try
            {
                _layoutPreset = layout.Preset;
                OnPropertyChanged(nameof(LayoutPreset));
                ShowToolbar = layout.ShowToolbar;
                ShowSearchAndFilter = layout.ShowSearchAndFilter;
                ShowSummary = layout.ShowSummary;
                ShowProgressBar = layout.ShowProgressBar;
                ShowStatusBar = layout.ShowStatusBar;
                ShowType = layout.ShowType;
                ShowCheckboxes = layout.ShowCheckboxes;
                StackSummary = layout.StackSummary;
                SlimWindow = layout.SlimWindow;
                TextSize = layout.TextSize;
            }
            finally
            {
                _loadingPreset = false;
            }
        }

        #endregion

        public bool HotkeysEnabled
        {
            get => _hotkeysEnabled;
            set => SetProperty(ref _hotkeysEnabled, value);
        }

        public bool GlobalHotkeys
        {
            get => _globalHotkeys;
            set => SetProperty(ref _globalHotkeys, value);
        }

        public bool UseSelectedEntry
        {
            get => _useSelectedEntry;
            set => SetProperty(ref _useSelectedEntry, value);
        }

        /// <summary>Write the edited values back into the real settings.</summary>
        public void ApplyTo(AppSettings settings)
        {
            settings.CheckForUpdatesOnStartup = CheckForUpdatesOnStartup;
            settings.AlwaysOnTop = AlwaysOnTop;
            settings.SortMode = SortMode;
            settings.Theme = Theme;
            settings.Hotkeys.Enabled = HotkeysEnabled;
            settings.Hotkeys.Global = GlobalHotkeys;
            settings.Hotkeys.UseSelectedEntry = UseSelectedEntry;

            foreach (HotkeyBindingViewModel binding in Bindings)
                settings.Hotkeys.SetBinding(binding.Action, binding.Gesture);

            LayoutSettings layout = new()
            {
                Preset = LayoutPreset,
                ShowToolbar = ShowToolbar,
                ShowSearchAndFilter = ShowSearchAndFilter,
                ShowSummary = ShowSummary,
                ShowProgressBar = ShowProgressBar,
                ShowStatusBar = ShowStatusBar,
                ShowType = ShowType,
                ShowCheckboxes = ShowCheckboxes,
                StackSummary = StackSummary,
                SlimWindow = SlimWindow,
                TextSize = TextSize,
                WindowWidth = settings.Layout.WindowWidth,
                WindowHeight = settings.Layout.WindowHeight
            };

            // A ready-made layout comes with its own window size.
            if (LayoutPreset != LayoutPreset.Custom && LayoutPreset != settings.Layout.Preset)
            {
                LayoutSettings preset = LayoutSettings.ForPreset(LayoutPreset);
                layout.WindowWidth = preset.WindowWidth;
                layout.WindowHeight = preset.WindowHeight;
            }

            if (_customPicked && settings.Layout.Preset != LayoutPreset.Custom)
            {
                layout.WindowWidth = _customLayout!.WindowWidth;
                layout.WindowHeight = _customLayout!.WindowHeight;
            }

            layout.Normalize();
            settings.RememberCustomLayout();
            settings.Layout = layout;
        }
    }
}
