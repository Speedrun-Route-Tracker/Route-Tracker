using System.Collections.ObjectModel;
using System.Globalization;

namespace RouteTracker.ViewModels
{
    /// <summary>Progress of one route entry type, e.g. 12 of 50 chests.</summary>
    public sealed record TypeProgress(string Type, int Completed, int Total)
    {
        public string Text => $"{Completed} / {Total}";
    }

    /// <summary>Completion statistics of the current route. Skipped entries are not counted.</summary>
    public sealed class RouteStatsViewModel : ObservableObject
    {
        private int _completed;
        private int _total;
        private string _percentText = "0.00%";

        public ObservableCollection<TypeProgress> ByType { get; } = [];

        public int Completed
        {
            get => _completed;
            private set => SetProperty(ref _completed, value);
        }

        public int Total
        {
            get => _total;
            private set => SetProperty(ref _total, value);
        }

        public string PercentText
        {
            get => _percentText;
            private set => SetProperty(ref _percentText, value);
        }

        /// <summary>Percentage of the route completed, 0 to 100.</summary>
        public double Percent { get; private set; }

        public void Update(IReadOnlyCollection<RouteItemViewModel> items)
        {
            List<RouteItemViewModel> counted = [.. items.Where(i => !i.IsSkipped)];

            Total = counted.Count;
            Completed = counted.Count(i => i.IsCompleted);
            Percent = Total > 0 ? Math.Round((double)Completed / Total * 100, 2) : 0;
            OnPropertyChanged(nameof(Percent));
            PercentText = Percent.ToString("0.00", CultureInfo.CurrentCulture) + "%";

            List<TypeProgress> rows = [.. counted
                .GroupBy(i => i.Type, StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Key.Length > 0)
                .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
                .Select(g => new TypeProgress(g.Key, g.Count(i => i.IsCompleted), g.Count()))];

            // Only touch the list when something changed so an open window does not flicker every tick.
            if (!rows.SequenceEqual(ByType))
            {
                ByType.Clear();
                foreach (TypeProgress row in rows)
                    ByType.Add(row);
            }
        }
    }
}
