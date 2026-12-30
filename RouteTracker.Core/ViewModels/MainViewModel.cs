using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using Route_Plugin_Base;
using Route_Plugin_Base.Utils;
using RouteTracker.Managers;
using RouteTracker.Models;
using RouteTracker.Routes;
using RouteTracker.Services;

namespace RouteTracker.ViewModels
{
    /// <summary>
    ///  Everything the main window shows and does: the active plugin, the route list with its search, type filter
    ///  and sorting, manual complete/skip/undo, and saving those manual changes.
    /// </summary>
    public sealed class MainViewModel : ObservableObject, IDisposable
    {
        private readonly SettingsManager _settingsManager;
        private readonly PluginManager _plugins;
        private readonly LoggingManager _log;
        private readonly SearchHistoryManager _history;
        private readonly ProgressManager _progress;
        private readonly UpdateManager _updates;
        private readonly PluginRunner _runner;
        private readonly IWindowService _windows;

        private readonly SemaphoreSlim _activationGate = new(1, 1);
        private readonly List<RouteItemViewModel> _allItems = [];

        private IPluginBase? _activePlugin;
        private bool _dialogFromHotkeyOpen;
        private IPluginBase? _selectedPlugin;
        private RouteItemViewModel? _selectedItem;
        private string _searchText = string.Empty;
        private string _filterLabel = "All types";
        private string _completionText = "Completion: 0.00%";
        private string _currentLocationText = "Current Location: ";
        private string _statusText = string.Empty;
        private bool _isAlwaysOnTop;
        private bool _suspendFilter;

        public MainViewModel(
            SettingsManager settingsManager,
            PluginManager plugins,
            LoggingManager log,
            SearchHistoryManager history,
            ProgressManager progress,
            UpdateManager updates,
            IWindowService windows,
            SynchronizationContext? uiContext)
        {
            _settingsManager = settingsManager;
            _plugins = plugins;
            _log = log;
            _history = history;
            _progress = progress;
            _updates = updates;
            _windows = windows;

            _runner = new PluginRunner(log, uiContext);
            _runner.Ticked += OnTicked;

            // A stats window can be closed with its X button, so the checkmarks in the Stats drop-down follow the real window state.
            _windows.StatsWindowsChanged += (_, _) =>
            {
                OnPropertyChanged(nameof(IsGameStatsOpen));
                OnPropertyChanged(nameof(IsRouteStatsOpen));
            };

            ClearFiltersCommand = new RelayCommand(ClearFilters);
            ShowGameStatsCommand = new RelayCommand(ShowGameStats);
            ShowRouteStatsCommand = new RelayCommand(ShowRouteStats);
            OpenSettingsCommand = new RelayCommand(OpenSettings);
            OpenPluginsCommand = new RelayCommand(OpenPlugins);
            OpenRouteFileCommand = new AsyncRelayCommand(OpenRouteFileAsync);
            SetLayoutPresetCommand = new RelayCommand<LayoutPreset>(SetLayoutPreset);
            Settings.Layout.Normalize();

            UpdateStatus();
        }

        #region Layout

        // What the window shows. Every value comes straight from the saved layout settings.
        public bool ShowToolbar => Settings.Layout.ShowToolbar;
        public bool ShowSearchAndFilter => Settings.Layout.ShowSearchAndFilter;
        public bool ShowTopBar => Settings.Layout.ShowToolbar || Settings.Layout.ShowSearchAndFilter;
        public bool ShowSummary => Settings.Layout.ShowSummary;
        public bool ShowProgressBar => Settings.Layout.ShowProgressBar;
        public bool ShowSummaryArea => Settings.Layout.ShowSummary || Settings.Layout.ShowProgressBar;
        public bool ShowStatusBar => Settings.Layout.ShowStatusBar;
        public bool ShowType => Settings.Layout.ShowType;
        public bool ShowCheckboxes => Settings.Layout.ShowCheckboxes;
        public bool IsSummaryStacked => Settings.Layout.StackSummary;
        public bool IsSlimWindow => Settings.Layout.SlimWindow;

        public double FontSize => Settings.Layout.TextSize switch
        {
            TextSize.Small => 11,
            TextSize.Large => 15,
            _ => 13
        };

        public double SummaryFontSize => FontSize + 3;

        /// <summary>The window cannot get narrower than what the visible toolbar needs.</summary>
        public double MinWindowWidth => Settings.Layout.ShowToolbar
            ? (Settings.Layout.ShowSearchAndFilter ? 980 : 760)
            : (Settings.Layout.ShowSearchAndFilter ? 520 : 220);

        public double WindowWidth => Settings.Layout.WindowWidth;
        public double WindowHeight => Settings.Layout.WindowHeight;

        /// <summary>Raised when the window should change to the size of the layout that was just picked.</summary>
        public event EventHandler? WindowSizeRequested;

        private static readonly string[] LayoutProperties =
        [
            nameof(ShowToolbar), nameof(ShowSearchAndFilter), nameof(ShowTopBar), nameof(ShowSummary), nameof(ShowProgressBar),
            nameof(ShowSummaryArea), nameof(ShowStatusBar), nameof(ShowType), nameof(ShowCheckboxes), nameof(IsSummaryStacked),
            nameof(IsSlimWindow), nameof(FontSize), nameof(SummaryFontSize), nameof(MinWindowWidth)
        ];

        private void RaiseLayoutChanged()
        {
            foreach (string name in LayoutProperties)
                OnPropertyChanged(name);
        }

        public event EventHandler? WindowSizeNeeded;
        
        private void SetLayoutPreset(LayoutPreset preset)
        {
            WindowSizeNeeded?.Invoke(this, EventArgs.Empty);
            Settings.RememberCustomLayout(); // Keep the custom layout before it gets replaced.
            LayoutSettings layout = preset == LayoutPreset.Custom ? Settings.CustomLayout?.Clone() ?? Settings.Layout.Clone() : LayoutSettings.ForPreset(preset);
            layout.Preset = preset;
            Settings.Layout = layout;
            Settings.Layout.Normalize();
            _settingsManager.Save();
            RaiseLayoutChanged();
            WindowSizeRequested?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>Remember the window size so it opens the same way next time.</summary>
        public void RememberWindowSize(double width, double height)
        {
            if (width > 0 && height > 0)
            {
                Settings.Layout.WindowWidth = Math.Round(width);
                Settings.Layout.WindowHeight = Math.Round(height);
            }
        }

        #endregion

        #region Bindable state

        public ObservableCollection<RouteItemViewModel> Items { get; } = [];
        public ObservableCollection<TypeFilterOption> TypeFilters { get; } = [];
        public ObservableCollection<string> SearchHistory { get; } = [];
        public ObservableCollection<IPluginBase> Plugins => _plugins.Plugins;

        public GameStatsViewModel GameStats { get; } = new();
        public RouteStatsViewModel RouteStats { get; } = new();

        /// <summary>Checkmark in the Stats drop-down. Setting it opens or closes the game stats window.</summary>
        public bool IsGameStatsOpen
        {
            get => _windows.IsGameStatsOpen;
            set
            {
                if (value)
                    ShowGameStats();
                else
                    _windows.CloseGameStats();
            }
        }

        /// <summary>Checkmark in the Stats drop-down. Setting it opens or closes the route stats window.</summary>
        public bool IsRouteStatsOpen
        {
            get => _windows.IsRouteStatsOpen;
            set
            {
                if (value)
                    ShowRouteStats();
                else
                    _windows.CloseRouteStats();
            }
        }

        public ICommand ClearFiltersCommand { get; }
        public ICommand ShowGameStatsCommand { get; }
        public ICommand ShowRouteStatsCommand { get; }
        public ICommand OpenSettingsCommand { get; }
        public ICommand OpenPluginsCommand { get; }

        /// <summary>The "Load Route..." button: pick a TSV/CSV file and track it manually.</summary>
        public ICommand OpenRouteFileCommand { get; }

        /// <summary>Right-click menu: switch to a ready-made layout (Normal, Compact, Mini, Overlay).</summary>
        public ICommand SetLayoutPresetCommand { get; }

        /// <summary>Raised when the list should scroll to an item (the first unfinished entry).</summary>
        public event EventHandler<RouteItemViewModel>? ScrollToItemRequested;

        /// <summary>Raised after the settings dialog was saved, so hotkeys can be registered again.</summary>
        public event EventHandler? HotkeysChanged;

        public HotkeySettings Hotkeys => _settingsManager.Settings.Hotkeys;
        private AppSettings Settings => _settingsManager.Settings;

        /// <summary>The plugin picked in the drop-down. Setting it starts that plugin.</summary>
        public IPluginBase? SelectedPlugin
        {
            get => _selectedPlugin;
            set
            {
                if (_selectedPlugin == value)
                    return;

                _selectedPlugin = value;
                OnPropertyChanged();
                _ = ActivatePluginAsync(value);
            }
        }

        public RouteItemViewModel? SelectedItem
        {
            get => _selectedItem;
            set => SetProperty(ref _selectedItem, value);
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetProperty(ref _searchText, value ?? string.Empty) && !_suspendFilter)
                    ApplyView();
            }
        }

        public string FilterLabel
        {
            get => _filterLabel;
            private set => SetProperty(ref _filterLabel, value);
        }

        public string CompletionText
        {
            get => _completionText;
            private set => SetProperty(ref _completionText, value);
        }

        public string CurrentLocationText
        {
            get => _currentLocationText;
            private set => SetProperty(ref _currentLocationText, value);
        }

        public string StatusText
        {
            get => _statusText;
            private set => SetProperty(ref _statusText, value);
        }

        public bool IsAlwaysOnTop
        {
            get => _isAlwaysOnTop;
            private set => SetProperty(ref _isAlwaysOnTop, value);
        }

        #endregion

        #region Startup and shutdown

        /// <summary>Load plugins, restart the plugin that was used last time and check for updates.</summary>
        public async Task InitializeAsync()
        {
            IsAlwaysOnTop = Settings.AlwaysOnTop;
            ReloadSearchHistory();
            _plugins.LoadPlugins();

            string? lastPlugin = Settings.LastUsedPlugin;
            IPluginBase? plugin = lastPlugin == null ? null : _plugins.Plugins.FirstOrDefault(p => p.Name == lastPlugin);
            if (Settings.LastRouteFile is { Length: > 0 } lastFile && File.Exists(lastFile))
            {
                await LoadRouteFileAsync(lastFile, showErrors: false);
            }
            else if (plugin != null)
            {
                _selectedPlugin = plugin;
                OnPropertyChanged(nameof(SelectedPlugin));
                await ActivatePluginAsync(plugin);
            }

            if (Settings.CheckForUpdatesOnStartup)
                await CheckForUpdatesAsync();
        }

        /// <summary>Stop the plugin and save the settings. Call when the window closes.</summary>
        public void Shutdown()
        {
            _runner.StopAsync().GetAwaiter().GetResult();
            _plugins.SetActivePlugin(null);
            _activePlugin = null;
            _settingsManager.Save();
        }

        public void Dispose()
        {
            _runner.Dispose();
            _activationGate.Dispose();
        }

        private async Task CheckForUpdatesAsync()
        {
            UpdateInfo? update = await _updates.CheckForUpdateAsync();
            if (update == null)
                return;

            if (_windows.Confirm(
                "Update available",
                $"A new version of Route Tracker is available.\n\nCurrent version: {update.Current}\nLatest version: {update.Latest}\n\nOpen the download page?"))
            {
                _windows.OpenUrl(update.ReleaseUrl);
            }
        }

        #endregion

        #region Plugin switching and ticking

        private async Task ActivatePluginAsync(IPluginBase? plugin)
        {
            await _activationGate.WaitAsync();
            try
            {
                if (plugin == _activePlugin && (plugin == null || _runner.IsRunning))
                    return;

                await _runner.StopAsync();

                _activePlugin = null;
                _allItems.Clear();
                Items.Clear();
                ClearTypeFilters();

                bool started = _plugins.SetActivePlugin(plugin);
                if (plugin != null && !started)
                {
                    _windows.ShowMessage("Plugin error", $"{plugin.Name} could not be started. See the log for details.");
                    _selectedPlugin = null;
                    OnPropertyChanged(nameof(SelectedPlugin));
                    plugin = null;
                }

                if (plugin != null)
                {
                    _activePlugin = plugin;
                    lock (plugin.RouteLock)
                    {
                        _progress.Load(plugin.Name, plugin.Route);
                        BuildItems(plugin);
                    }
                    _runner.Start(plugin);
                }

                // Remember what to start next time: a route file by its path, a plugin by its name.
                Settings.LastRouteFile = (plugin as FileRoutePlugin)?.FilePath;
                Settings.LastUsedPlugin = plugin is FileRoutePlugin ? null : plugin?.Name;
                _settingsManager.Save();

                RefreshSummary();
                UpdateStatus();
                ScrollToFirstIncomplete();
            }
            catch (Exception ex)
            {
                _log.Error("Switching plugin failed.", ex);
            }
            finally
            {
                _activationGate.Release();
            }
        }

        // Runs on the UI thread after each plugin tick.
        private void OnTicked()
        {
            IPluginBase? plugin = _activePlugin;
            if (plugin == null)
                return;

            bool changed = false;
            lock (plugin.RouteLock)
            {
                if (RouteWasReplaced(plugin))
                {
                    // A reloaded route has new entries, so the manual changes have to be put back on them.
                    _progress.Load(plugin.Name, plugin.Route);
                    BuildItems(plugin);
                    changed = true;
                }
                else
                {
                    foreach (RouteItemViewModel item in _allItems)
                        changed |= item.Refresh();
                }
            }

            GameStats.Update(plugin.GameName, plugin.Stats);
            UpdateStatus();

            if (changed)
                OnRouteStateChanged(plugin);
        }

        // The plugin is allowed to add, remove or reorder route parts, so compare by reference.
        private bool RouteWasReplaced(IPluginBase plugin)
        {
            if (plugin.Route.Count != _allItems.Count)
                return true;

            for (int i = 0; i < _allItems.Count; i++)
            {
                if (!ReferenceEquals(_allItems[i].Part, plugin.Route[i]))
                    return true;
            }

            return false;
        }

        // The caller holds the plugin's route lock.
        private void BuildItems(IPluginBase plugin)
        {
            _allItems.Clear();
            foreach (RoutePart part in plugin.Route)
                _allItems.Add(new RouteItemViewModel(part, CompleteItem, SkipItem, UndoItem));

            RebuildTypeFilters();
            ApplyView();
        }

        private void UpdateStatus()
        {
            IPluginBase? plugin = _activePlugin;
            if (plugin == null)
            {
                StatusText = "No game selected. Pick one from the list, open Plugins to install one, or use Load Route to open a route file.";
                return;
            }

            if (plugin is FileRoutePlugin)
            {
                StatusText = Hotkeys.Enabled
                    ? $"{plugin.GameName}: manual tracking. Complete, skip and undo entries with your hotkeys."
                    : $"{plugin.GameName}: manual tracking. Turn on hotkeys in Settings to complete entries.";
                return;
            }

            StatusText = string.IsNullOrEmpty(plugin.Status) ? plugin.GameName : $"{plugin.GameName}: {plugin.Status}";
        }

        private void OnRouteStateChanged(IPluginBase plugin)
        {
            ApplyView();
            RefreshSummary();
            ScrollToFirstIncomplete();
        }

        #endregion

        #region Manual complete, skip and undo

        private void CompleteItem(RouteItemViewModel item) => ChangeState(item, part =>
        {
            part.IsSkipped = false; // ticking a skipped entry brings it back
            part.IsCompleted = true;
            part.IsManuallyCompleted = true;
        });

        private void SkipItem(RouteItemViewModel item) => ChangeState(item, part => part.IsSkipped = true);

        private void UndoItem(RouteItemViewModel item) => ChangeState(item, part =>
        {
            part.IsCompleted = false;
            part.IsSkipped = false;
            part.IsManuallyCompleted = false;
        });

        private void ChangeState(RouteItemViewModel item, Action<RoutePart> change)
        {
            IPluginBase? plugin = _activePlugin;
            if (plugin == null)
                return;

            lock (plugin.RouteLock)
            {
                change(item.Part);
                item.Refresh();
                _progress.Save(plugin.Name, plugin.Route);
            }

            OnRouteStateChanged(plugin);
        }

        private RouteItemViewModel? FirstUnfinished()
            => _allItems.FirstOrDefault(i => !i.IsCompleted && !i.IsSkipped);

        // Hotkeys act on the selected row when "use selected entry" is on, otherwise on the first unfinished entry.
        private RouteItemViewModel? ActionTarget()
            => Hotkeys.UseSelectedEntry && SelectedItem != null ? SelectedItem : FirstUnfinished();

        // Undo goes back to the selected entry if it was completed or skipped, otherwise to the last completed
        // entry in route order, and if there is none, the last skipped one.
        private RouteItemViewModel? UndoTarget()
        {
            if (Hotkeys.UseSelectedEntry && SelectedItem is { } selected && (selected.IsCompleted || selected.IsSkipped))
                return selected;

            return _allItems.Where(i => i.IsCompleted).OrderByDescending(i => i.Id).FirstOrDefault()
                ?? _allItems.Where(i => i.IsSkipped).OrderByDescending(i => i.Id).FirstOrDefault();
        }

        /// <summary>Run the action assigned to a hotkey.</summary>
        public void ExecuteHotkey(HotkeyAction action)
        {
            switch (action)
            {
                case HotkeyAction.CompleteEntry:
                    if (ActionTarget() is { } toComplete)
                        CompleteItem(toComplete);
                    break;
                case HotkeyAction.SkipEntry:
                    if (ActionTarget() is { } toSkip)
                        SkipItem(toSkip);
                    break;
                case HotkeyAction.UndoEntry:
                    if (UndoTarget() is { } toUndo)
                        UndoItem(toUndo);
                    break;
                case HotkeyAction.ClearFilters:
                    ClearFilters();
                    break;
                case HotkeyAction.ShowGameStats:
                    ShowGameStats();
                    break;
                case HotkeyAction.ShowRouteStats:
                    ShowRouteStats();
                    break;
                case HotkeyAction.ToggleAlwaysOnTop:
                    Settings.AlwaysOnTop = !Settings.AlwaysOnTop;
                    IsAlwaysOnTop = Settings.AlwaysOnTop;
                    _settingsManager.Save();
                    break;
                case HotkeyAction.OpenPlugins:
                    RunDialogFromHotkey(OpenPlugins);
                    break;
                case HotkeyAction.LoadRoute:
                    RunDialogFromHotkey(() => _ = OpenRouteFileAsync());
                    break;
                case HotkeyAction.NextSortMode:
                    Settings.SortMode = (SortMode)(((int)Settings.SortMode + 1) % Enum.GetValues<SortMode>().Length);
                    _settingsManager.Save();
                    ApplyView();
                    ScrollToFirstIncomplete();
                    break;
            }
        }

        // A global hotkey can fire while one of these dialogs is already open; ignore it instead of stacking dialogs.
        private void RunDialogFromHotkey(Action open)
        {
            if (_dialogFromHotkeyOpen)
                return;

            _dialogFromHotkeyOpen = true;
            try
            {
                open();
            }
            finally
            {
                _dialogFromHotkeyOpen = false;
            }
        }

        #endregion

        #region Filtering and sorting

        private void ClearTypeFilters()
        {
            foreach (TypeFilterOption option in TypeFilters)
                option.PropertyChanged -= OnTypeFilterChanged;
            TypeFilters.Clear();
            UpdateFilterLabel();
        }

        // Keeps the boxes the user ticked when the route changes underneath them.
        private void RebuildTypeFilters()
        {
            HashSet<string> ticked = [.. TypeFilters.Where(t => t.IsChecked).Select(t => t.Name)];
            ClearTypeFilters();

            foreach (string type in _allItems
                .Select(i => i.Type)
                .Where(t => t.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(t => t, StringComparer.OrdinalIgnoreCase))
            {
                TypeFilterOption option = new(type) { IsChecked = ticked.Contains(type) };
                option.PropertyChanged += OnTypeFilterChanged;
                TypeFilters.Add(option);
            }

            UpdateFilterLabel();
        }

        private void OnTypeFilterChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (_suspendFilter)
                return;

            UpdateFilterLabel();
            ApplyView();
        }

        private void UpdateFilterLabel()
        {
            List<string> ticked = [.. TypeFilters.Where(t => t.IsChecked).Select(t => t.Name)];
            FilterLabel = ticked.Count switch
            {
                0 => "All types",
                1 => ticked[0],
                _ => $"{ticked.Count} types"
            };
        }

        private void ClearFilters()
        {
            _suspendFilter = true;
            SearchText = string.Empty;
            foreach (TypeFilterOption option in TypeFilters)
                option.IsChecked = false;
            _suspendFilter = false;

            UpdateFilterLabel();
            ApplyView();
        }

        /// <summary>Remember the current search text. Call when the search box loses focus or Enter is pressed.</summary>
        public void CommitSearch()
        {
            if (string.IsNullOrWhiteSpace(SearchText))
                return;

            _history.Add(SearchText);
            ReloadSearchHistory();
        }

        private void ReloadSearchHistory()
        {
            SearchHistory.Clear();
            foreach (string term in _history.Load())
                SearchHistory.Add(term);
        }

        // Works out which rows should be shown and in which order, then updates the visible list in place.
        private void ApplyView()
        {
            IEnumerable<RouteItemViewModel> query = _allItems.Where(i => !i.IsSkipped);

            string search = SearchText.Trim();
            if (search.Length > 0)
                query = query.Where(i => i.Matches(search));

            HashSet<string> types = [.. TypeFilters.Where(t => t.IsChecked).Select(t => t.Name)];
            if (types.Count > 0)
                query = query.Where(i => types.Contains(i.Type, StringComparer.OrdinalIgnoreCase));

            // OrderBy is stable, so entries keep their route order inside each group.
            query = Settings.SortMode switch
            {
                SortMode.CompletedAtTop => query.OrderBy(i => i.IsCompleted ? 0 : 1),
                SortMode.CompletedAtBottom => query.OrderBy(i => i.IsCompleted ? 1 : 0),
                _ => query.Where(i => !i.IsCompleted)
            };

            SyncItems([.. query]);
        }

        // Moves, adds and removes rows instead of rebuilding the list, so the scroll position and selection survive.
        private void SyncItems(List<RouteItemViewModel> target)
        {
            HashSet<RouteItemViewModel> keep = [.. target];
            for (int i = Items.Count - 1; i >= 0; i--)
            {
                if (!keep.Contains(Items[i]))
                    Items.RemoveAt(i);
            }

            for (int i = 0; i < target.Count; i++)
            {
                if (i < Items.Count && ReferenceEquals(Items[i], target[i]))
                    continue;

                int current = Items.IndexOf(target[i]);
                if (current >= 0)
                    Items.Move(current, i);
                else
                    Items.Insert(i, target[i]);
            }
        }

        // How many completed entries stay visible above the first unfinished one when completed entries are on top.
        private const int CompletedEntriesShownAbove = 3;

        // Puts the list where the player is: with completed entries on top, the last few completed entries and then
        // the unfinished ones; otherwise the top of the route. The requested item is shown at the top of the list.
        private void ScrollToFirstIncomplete()
        {
            if (Items.Count == 0)
                return;

            int target = 0;
            if (Settings.SortMode == SortMode.CompletedAtTop)
            {
                int firstIncomplete = Items.ToList().FindIndex(i => !i.IsCompleted);
                if (firstIncomplete < 0)
                    firstIncomplete = Items.Count - 1; // everything is done: show the end of the route

                target = Math.Max(0, firstIncomplete - CompletedEntriesShownAbove);
            }

            ScrollToItemRequested?.Invoke(this, Items[target]);
        }

        private void RefreshSummary()
        {
            RouteStats.Update(_allItems);
            CompletionText = $"Completion: {RouteStats.PercentText}";

            RouteItemViewModel? next = FirstUnfinished();
            CurrentLocationText = $"Current Location: {next?.Location}";
        }

        #endregion

        #region Route files

        private async Task OpenRouteFileAsync()
        {
            string? path = _windows.PickRouteFile();
            if (path != null)
                await LoadRouteFileAsync(path, showErrors: true);
        }

        /// <summary>
        ///  Open a TSV/CSV route file and track it by hand. The file needs a header row with a Name column
        ///  (Type, Location and Coordinates columns are used when present). Also used when a file is dropped on the window.
        /// </summary>
        public async Task LoadRouteFileAsync(string path, bool showErrors)
        {
            RouteFileResult result = RouteFileParser.Load(path);
            if (!result.Success)
            {
                _log.Warning($"Could not open route file {path}: {result.Error}");
                if (showErrors)
                    _windows.ShowMessage("Could not open route file", result.Error!);
                return;
            }

            foreach (string warning in result.Warnings)
                _log.Warning($"{Path.GetFileName(path)}: {warning}");

            FileRoutePlugin plugin = new(path, result.Parts);
            _plugins.AddBuiltIn(plugin);

            // Select the new one first, then drop older route files from the list so the picker never loses its selection.
            _selectedPlugin = plugin;
            OnPropertyChanged(nameof(SelectedPlugin));
            await ActivatePluginAsync(plugin);

            foreach (FileRoutePlugin old in _plugins.Plugins.OfType<FileRoutePlugin>().Where(p => p != plugin).ToList())
                _plugins.Plugins.Remove(old);
        }

        #endregion

        #region Windows

        private void ShowGameStats()
        {
            GameStats.Update(_activePlugin?.GameName, _activePlugin?.Stats ?? new Dictionary<string, object>());
            _windows.ShowGameStats(GameStats);
        }

        private void ShowRouteStats()
        {
            RouteStats.Update(_allItems);
            _windows.ShowRouteStats(RouteStats);
        }

        private void OpenSettings()
        {
            WindowSizeNeeded?.Invoke(this, EventArgs.Empty);
            SettingsViewModel viewModel = new(Settings, ResetProgress, () => _windows.OpenFolder(_log.LogsFolder), _windows.ApplyTheme);
            if (!_windows.ShowSettingsDialog(viewModel))
            {
                _windows.ApplyTheme(Settings.Theme); // cancelled: undo the live theme preview
                return;
            }

            double previousWidth = Settings.Layout.WindowWidth;
            double previousHeight = Settings.Layout.WindowHeight;
            SortMode previousSortMode = Settings.SortMode;
            viewModel.ApplyTo(Settings);
            _settingsManager.Save();
            _windows.ApplyTheme(Settings.Theme);

            RaiseLayoutChanged();
            if (Settings.Layout.WindowWidth != previousWidth || Settings.Layout.WindowHeight != previousHeight)
                WindowSizeRequested?.Invoke(this, EventArgs.Empty);

            IsAlwaysOnTop = Settings.AlwaysOnTop;
            ApplyView();
            if (Settings.SortMode != previousSortMode)
                ScrollToFirstIncomplete();
            HotkeysChanged?.Invoke(this, EventArgs.Empty);
        }

        private void OpenPlugins()
            => _windows.ShowPluginsDialog(new PluginsViewModel(_plugins, _log, _windows, UninstallPluginAsync));

        private async Task<PluginOperationResult> UninstallPluginAsync(IPluginBase plugin)
        {
            if (plugin == _activePlugin)
            {
                _selectedPlugin = null;
                OnPropertyChanged(nameof(SelectedPlugin));
                await ActivatePluginAsync(null);
            }
            else if (_selectedPlugin == plugin)
            {
                _selectedPlugin = null;
                OnPropertyChanged(nameof(SelectedPlugin));
            }

            return _plugins.Uninstall(plugin);
        }

        private void ResetProgress()
        {
            IPluginBase? plugin = _activePlugin;
            if (plugin == null)
                return;

            if (!_windows.Confirm("Reset progress", "Mark every route entry as not done and bring back skipped entries?"))
                return;

            lock (plugin.RouteLock)
            {
                foreach (RoutePart part in plugin.Route)
                {
                    part.IsCompleted = false;
                    part.IsSkipped = false;
                    part.IsManuallyCompleted = false;
                }

                foreach (RouteItemViewModel item in _allItems)
                    item.Refresh();

                _progress.Save(plugin.Name, plugin.Route);
            }

            ApplyView();
            RefreshSummary();
        }

        #endregion
    }
}
