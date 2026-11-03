namespace Route_Plugin_Base
{
    /// <summary>
    ///  Base class every game plugin derives from. A plugin owns a route (a list of <see cref="RoutePart"/>),
    ///  keeps it up to date while the game runs, and exposes a few optional bits of information for the UI.
    /// </summary>
    public abstract class IPluginBase
    {
        /// <summary>
        ///  The name of the plugin, used to display in the UI.
        /// </summary>
        public abstract string Name { get; }

        /// <summary>
        ///  The version of the plugin, used to display in the UI and for update checks. This should be updated with each release of the plugin.
        /// </summary>
        public abstract Version Version { get; }

        /// <summary>
        ///  Each split of the route. Each route part, in game, may be a mission or collectible. The plugin should update this list as the player progresses through the game. The plugin may reorder the elements in this list.
        /// </summary>
        public List<RoutePart> Route { get; } = [];

        /// <summary>
        ///  Whether the plugin is currently initialized. Should be set to false when shutting down.
        /// </summary>
        public bool IsInitialized { get; set; } = false;

        /// <summary>
        ///  Runs when the plugin is enabled. This should be used to set up any necessary resources for the plugin and to initialize the route based on the current state of the game.
        /// </summary>
        public abstract void Initialize();

        /// <summary>
        ///  Runs when the plugin is disabled. This should be used to clean up any resources used by the plugin and to reset any changes made to the game's state.
        /// </summary>
        public abstract void Shutdown();

        /// <summary>
        ///  Runs every tick while the plugin is enabled. This is where the plugin should check for changes in the game's state and update the route accordingly.
        /// </summary>
        public abstract void Tick();

        #region Optional members (the host works fine if a plugin ignores these)

        /// <summary>
        ///  Human readable game name shown next to the plugin. Defaults to <see cref="Name"/>.
        /// </summary>
        public virtual string GameName => Name;

        /// <summary>
        ///  Whether the plugin is currently attached to the running game.
        /// </summary>
        public virtual bool IsConnected => false;

        /// <summary>
        ///  Short status line for the UI, e.g. "Waiting for AC4BFSP.exe" or "Connected".
        /// </summary>
        public virtual string Status => string.Empty;

        /// <summary>
        ///  Latest values read from the game, shown in the Game Stats window. Replace the dictionary on each tick
        ///  instead of mutating it so the UI can safely read it.
        /// </summary>
        public virtual IReadOnlyDictionary<string, object> Stats => EmptyStats;

        private static readonly Dictionary<string, object> EmptyStats = [];

        /// <summary>
        ///  Settings the user can change from the Plugins window. Return a fresh list with the current values each time
        ///  it is read: the host edits the returned objects, and throws them away when the user cancels.
        ///  An empty list means the plugin has no settings.
        /// </summary>
        public virtual IReadOnlyList<PluginOption> Options => NoOptions;

        /// <summary>
        ///  Called after the user pressed Save in the plugin options window, with the edited options. The host holds
        ///  <see cref="RouteLock"/>. Store the values and apply them (re-read the save, reconnect, ...).
        /// </summary>
        public virtual void ApplyOptions(IReadOnlyList<PluginOption> options) { }

        private static readonly List<PluginOption> NoOptions = [];

        /// <summary>
        ///  The host holds this lock while it calls <see cref="Initialize"/>, <see cref="Tick"/> and <see cref="Shutdown"/>,
        ///  and whenever it reads or edits <see cref="Route"/> from the UI. Plugins never need to take it themselves.
        /// </summary>
        public object RouteLock { get; } = new();

        /// <summary>
        ///  Raised when the plugin wants something written to the application log.
        /// </summary>
        public event EventHandler<string>? LogMessage;

        /// <summary>
        ///  Write a line to the application log.
        /// </summary>
        protected void Log(string message) => LogMessage?.Invoke(this, message);

        #endregion
    }
}
