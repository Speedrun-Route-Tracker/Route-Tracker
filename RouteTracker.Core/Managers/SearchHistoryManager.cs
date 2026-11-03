using System.Text.Json;
using RouteTracker.Util;

namespace RouteTracker.Managers
{
    /// <summary>
    ///  Remembers the most recent search terms (newest first) in History.json under AppData.
    /// </summary>
    public sealed class SearchHistoryManager
    {
        private const int MaxEntries = 20;

        private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
        private readonly string _historyFilePath = Path.Combine(AppPaths.SearchHistoryDirectory, "History.json");
        private readonly LoggingManager _log;
        private readonly object _gate = new();

        public SearchHistoryManager(LoggingManager log)
        {
            _log = log;
        }

        /// <summary>Add a term to the top of the history. Duplicates are moved to the top, empty terms are ignored.</summary>
        public void Add(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return;

            searchTerm = searchTerm.Trim();
            lock (_gate)
            {
                List<string> history = Load();
                history.RemoveAll(h => h.Equals(searchTerm, StringComparison.OrdinalIgnoreCase));
                history.Insert(0, searchTerm);
                if (history.Count > MaxEntries)
                    history.RemoveRange(MaxEntries, history.Count - MaxEntries);
                Save(history);
            }
        }

        /// <summary>The saved terms, newest first. Empty when there is no history or the file is unreadable.</summary>
        public List<string> Load()
        {
            lock (_gate)
            {
                if (!File.Exists(_historyFilePath))
                    return [];

                try
                {
                    return JsonSerializer.Deserialize<List<string>>(File.ReadAllText(_historyFilePath)) ?? [];
                }
                catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
                {
                    _log.Warning($"Could not read search history: {ex.Message}");
                    return [];
                }
            }
        }

        private void Save(List<string> history)
        {
            try
            {
                Directory.CreateDirectory(AppPaths.SearchHistoryDirectory);
                File.WriteAllText(_historyFilePath, JsonSerializer.Serialize(history, JsonOptions));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _log.Warning($"Could not save search history: {ex.Message}");
            }
        }
    }
}
