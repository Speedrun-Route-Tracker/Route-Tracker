using Route_Plugin_Base;

namespace RouteTracker.Routes
{
    /// <summary>
    ///  A route loaded from a TSV/CSV file with no game connection. Nothing completes by itself: entries are
    ///  completed, skipped and undone with the hotkeys. Useful for consoles, or for games without a plugin yet.
    /// </summary>
    public sealed class FileRoutePlugin : IPluginBase
    {
        private readonly List<RoutePart> _parts;

        public FileRoutePlugin(string filePath, IEnumerable<RoutePart> parts)
        {
            FilePath = filePath;
            _parts = [.. parts];
        }

        /// <summary>Full path of the route file this route was read from.</summary>
        public string FilePath { get; }

        // The name also decides the progress file name, so the same file always gets its manual changes back.
        public override string Name => $"Route file: {Path.GetFileNameWithoutExtension(FilePath)}";
        public override string GameName => Path.GetFileName(FilePath);
        public override Version Version => new(1, 0, 0);
        public override string Status => "manual tracking";

        public override void Initialize()
        {
            Route.Clear();
            foreach (RoutePart part in _parts)
            {
                part.IsCompleted = false;
                part.IsSkipped = false;
                part.IsManuallyCompleted = false;
            }

            Route.AddRange(_parts);
            IsInitialized = true;
        }

        public override void Shutdown() => IsInitialized = false;

        // There is no game to read.
        public override void Tick() { }
    }
}
