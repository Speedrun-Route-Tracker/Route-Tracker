namespace RouteTracker.Models
{
    /// <summary>How the route list is ordered.</summary>
    public enum SortMode
    {
        /// <summary>Completed entries first, then the ones still to do.</summary>
        CompletedAtTop,
        /// <summary>Entries still to do first, completed ones at the bottom.</summary>
        CompletedAtBottom,
        /// <summary>Completed entries are hidden.</summary>
        HideCompleted
    }

    /// <summary>
    ///  The color themes the app ships with. Each value needs a matching Themes/Palette.{Name}.xaml file in the WPF project.
    /// </summary>
    public enum AppTheme
    {
        Dark,
        Light,
        Midnight
    }

    /// <summary>Ready-made window layouts. <see cref="Custom"/> means the user picked individual parts to show.</summary>
    public enum LayoutPreset
    {
        /// <summary>Everything is shown.</summary>
        Normal,
        /// <summary>Everything except the search box and type filter.</summary>
        Compact,
        /// <summary>Only the completion summary and the route list, in a small window.</summary>
        Mini,
        /// <summary>A narrow, tall strip with a slim title bar, made to sit over a game or a stream.</summary>
        Overlay,
        /// <summary>The parts shown were chosen one by one in Settings.</summary>
        Custom
    }

    public enum TextSize
    {
        Small,
        Normal,
        Large
    }

    /// <summary>
    ///  Which parts of the main window are visible. Every part can be switched on or off on its own;
    ///  the presets are just ready-made combinations.
    /// </summary>
    public class LayoutSettings
    {
        public LayoutPreset Preset { get; set; } = LayoutPreset.Normal;

        /// <summary>Settings button, game picker, Plugins, Load Route and Stats.</summary>
        public bool ShowToolbar { get; set; } = true;

        /// <summary>Search box, type filter and Clear button.</summary>
        public bool ShowSearchAndFilter { get; set; } = true;

        /// <summary>The "Completion" and "Current Location" text.</summary>
        public bool ShowSummary { get; set; } = true;

        public bool ShowProgressBar { get; set; } = true;
        public bool ShowStatusBar { get; set; } = true;

        /// <summary>The grey entry type (Chest, Viewpoint, ...) on the right of each row. Hidden by default, handy for debugging.</summary>
        public bool ShowType { get; set; } = false;

        /// <summary>The checkbox that shows whether a row is completed.</summary>
        public bool ShowCheckboxes { get; set; } = true;

        /// <summary>Put "Current Location" under "Completion" instead of next to it (for narrow windows).</summary>
        public bool StackSummary { get; set; } = false;

        /// <summary>A slim title bar without minimize and maximize buttons.</summary>
        public bool SlimWindow { get; set; } = false;

        public TextSize TextSize { get; set; } = TextSize.Normal;

        public double WindowWidth { get; set; } = 1060;
        public double WindowHeight { get; set; } = 720;
        
        public LayoutSettings Clone()
        {
            return (LayoutSettings)MemberwiseClone();
        } 

        /// <summary>The settings of a ready-made layout (including its window size).</summary>
        public static LayoutSettings ForPreset(LayoutPreset preset) => preset switch
        {
            LayoutPreset.Compact => new LayoutSettings
            {
                Preset = preset, ShowSearchAndFilter = false, WindowWidth = 820, WindowHeight = 600
            },
            LayoutPreset.Mini => new LayoutSettings
            {
                Preset = preset, ShowToolbar = false, ShowSearchAndFilter = false, ShowStatusBar = false, ShowType = false,
                StackSummary = true, TextSize = TextSize.Small, WindowWidth = 420, WindowHeight = 420
            },
            LayoutPreset.Overlay => new LayoutSettings
            {
                Preset = preset, ShowToolbar = false, ShowSearchAndFilter = false, ShowProgressBar = false, ShowStatusBar = false,
                ShowType = false, StackSummary = true, SlimWindow = true, TextSize = TextSize.Small, WindowWidth = 300, WindowHeight = 800
            },
            _ => new LayoutSettings { Preset = LayoutPreset.Normal }
        };

        /// <summary>
        ///  Make sure there is always a way back: right-clicking the toolbar, the summary or the status bar opens Settings,
        ///  so at least one of them has to stay visible.
        /// </summary>
        public void Normalize()
        {
            if (!ShowToolbar && !ShowSearchAndFilter && !ShowSummary && !ShowStatusBar)
                ShowStatusBar = true;
        }
    }

    /// <summary>Things a hotkey can trigger.</summary>
    public enum HotkeyAction
    {
        CompleteEntry,
        SkipEntry,
        UndoEntry,
        ClearFilters,
        ShowGameStats,
        ShowRouteStats,
        ToggleAlwaysOnTop,
        NextSortMode,
        OpenPlugins,
        LoadRoute
    }

    public class HotkeySettings
    {
        /// <summary>Master switch for all hotkeys.</summary>
        public bool Enabled { get; set; } = false;

        /// <summary>True: hotkeys work while the game has focus. False: only while Route Tracker is focused.</summary>
        public bool Global { get; set; } = false;

        /// <summary>True: complete/skip/undo act on the selected row. False: they act on the first unfinished entry.</summary>
        public bool UseSelectedEntry { get; set; } = false;

        /// <summary>Action name (see <see cref="HotkeyAction"/>) to key combination, e.g. "Ctrl+Shift+C". Missing or empty means unassigned.</summary>
        public Dictionary<string, string> Bindings { get; set; } = [];

        public string GetBinding(HotkeyAction action)
            => Bindings.TryGetValue(action.ToString(), out string? gesture) ? gesture : string.Empty;

        public void SetBinding(HotkeyAction action, string gesture)
        {
            if (string.IsNullOrWhiteSpace(gesture))
                Bindings.Remove(action.ToString());
            else
                Bindings[action.ToString()] = gesture;
        }
    }

    public class AppSettings
    {
        public bool CheckForUpdatesOnStartup { get; set; } = true;
        public bool AlwaysOnTop { get; set; } = false;
        public SortMode SortMode { get; set; } = SortMode.CompletedAtTop;

        /// <summary>Color theme of every window.</summary>
        public AppTheme Theme { get; set; } = AppTheme.Dark;

        /// <summary>Name of the plugin that was active when the app was closed. It is started again on the next launch.</summary>
        public string? LastUsedPlugin { get; set; } = null;

        /// <summary>Path of the route file that was open when the app was closed (when a route file, not a plugin, was in use).</summary>
        public string? LastRouteFile { get; set; } = null;

        public HotkeySettings Hotkeys { get; set; } = new();

        public LayoutSettings Layout { get; set; } = new();

        /// <summary>The user's own layout, kept while a ready-made one is in use. Null until there is one.</summary>
        public LayoutSettings? CustomLayout { get; set; } = null;

        /// <summary>Call before replacing Layout, so a custom layout is not lost.</summary>
        public void RememberCustomLayout() 
        { 
            if (Layout.Preset == LayoutPreset.Custom)
            {
                CustomLayout = Layout.Clone();
            }
        }
    }
}
