using Route_Plugin_Base;

namespace Route_Tracker
{
    // ==========MY NOTES==============
    // Handles game-specific route completion logic
    // Keeps completion logic separate from RouteManager to avoid bloating that class
    // Supports multiple games through polymorphic dispatch
    public class CompletionManager
    {
        private readonly GameConnectionManager _connection;
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Interoperability", "IDE0290",
        Justification = "it breaks everything")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Interoperability", "IDE0079",
        Justification = "it breaks everything")]
        public CompletionManager(GameConnectionManager connection)
        {
            _connection = connection;
        }
        // ==========MY NOTES==============
        // Main entry point for checking completion - delegates to game-specific logic
        // Called by RouteManager.CheckCompletion() to keep existing API intact
        public bool CheckEntryCompletion(RouteEntry entry, GameStatsEventArgs statsEvent)
        {
            if (string.IsNullOrEmpty(entry.Type))
                return false;

            var gameName = _connection.CurrentGameName;
            if (string.IsNullOrEmpty(gameName))
                return false;

            if (!_connection.plugins.TryGetValue(gameName, out var plugin))
                return false;

            var gameStats = _connection.GameStats;
            if (gameStats == null)
                return false;

            return plugin.CheckCompletion(entry, statsEvent, gameStats);
        }
    }
}