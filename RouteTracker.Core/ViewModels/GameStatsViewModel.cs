using System.Collections.ObjectModel;
using System.Globalization;

namespace RouteTracker.ViewModels
{
    /// <summary>One line of the game stats window.</summary>
    public sealed class StatEntry(string key, string value) : ObservableObject
    {
        private string _value = value;

        public string Key { get; } = key;

        public string Value
        {
            get => _value;
            set => SetProperty(ref _value, value);
        }
    }

    /// <summary>Live values read from the game by the active plugin.</summary>
    public sealed class GameStatsViewModel : ObservableObject
    {
        private string _title = "Game Stats";
        private bool _hasStats;

        public ObservableCollection<StatEntry> Entries { get; } = [];

        public string Title
        {
            get => _title;
            private set => SetProperty(ref _title, value);
        }

        public bool HasStats
        {
            get => _hasStats;
            private set => SetProperty(ref _hasStats, value);
        }

        /// <summary>Update the list in place so the window does not flicker or lose its scroll position.</summary>
        public void Update(string? gameName, IReadOnlyDictionary<string, object> stats)
        {
            Title = string.IsNullOrEmpty(gameName) ? "Game Stats" : $"Game Stats - {gameName}";
            HasStats = stats.Count > 0;

            for (int i = Entries.Count - 1; i >= 0; i--)
            {
                if (!stats.ContainsKey(Entries[i].Key))
                    Entries.RemoveAt(i);
            }

            foreach ((string key, object value) in stats)
            {
                string text = Format(value);
                StatEntry? existing = Entries.FirstOrDefault(e => e.Key == key);
                if (existing != null)
                    existing.Value = text;
                else
                    Entries.Add(new StatEntry(key, text));
            }
        }

        private static string Format(object value) => value switch
        {
            bool b => b ? "Yes" : "No",
            float f => f.ToString("0.##", CultureInfo.CurrentCulture),
            double d => d.ToString("0.##", CultureInfo.CurrentCulture),
            _ => Convert.ToString(value, CultureInfo.CurrentCulture) ?? string.Empty
        };
    }
}
