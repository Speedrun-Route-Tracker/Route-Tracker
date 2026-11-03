namespace RouteTracker.Util
{
    /// <summary>
    ///  Where the app keeps its files. Everything lives next to the executable, except the search history
    ///  which stays in AppData like it always has.
    /// </summary>
    public static class AppPaths
    {
        public static string BaseDirectory => AppContext.BaseDirectory;
        public static string SettingsFile => Path.Combine(BaseDirectory, "settings.yaml");
        public static string LogsDirectory => Path.Combine(BaseDirectory, "Logs");
        public static string PluginsDirectory => Path.Combine(BaseDirectory, "Plugins");
        public static string ProgressDirectory => Path.Combine(BaseDirectory, "Progress");

        public static string SearchHistoryDirectory => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "RouteTracker",
            "Route Tracker json files");
    }
}
