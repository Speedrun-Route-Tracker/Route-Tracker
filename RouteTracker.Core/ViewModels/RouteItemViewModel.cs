using System.Windows.Input;
using Route_Plugin_Base;

namespace RouteTracker.ViewModels
{
    /// <summary>
    ///  One row of the route list. Wraps a <see cref="RoutePart"/> and raises change notifications when the
    ///  part's completed/skipped state changes. <see cref="Refresh"/> must be called while the route lock is held.
    /// </summary>
    public sealed class RouteItemViewModel : ObservableObject
    {
        private bool _isCompleted;
        private bool _isSkipped;

        public RouteItemViewModel(RoutePart part, Action<RouteItemViewModel> complete, Action<RouteItemViewModel> skip, Action<RouteItemViewModel> undo)
        {
            Part = part;
            _isCompleted = part.IsCompleted;
            _isSkipped = part.IsSkipped;

            CompleteCommand = new RelayCommand(() => complete(this));
            SkipCommand = new RelayCommand(() => skip(this));
            UndoCommand = new RelayCommand(() => undo(this));

            // The right-click menu: "Mark as completed" is ticked while the entry is completed; clicking it again undoes it.
            ToggleCommand = new RelayCommand(() =>
            {
                if (_isCompleted)
                    undo(this);
                else
                    complete(this);
            });
        }

        public RoutePart Part { get; }

        public int Id => Part.Id;
        public string Name => Part.Name;
        public string Type => Part.Type;
        public string Location => Part.Location;
        public string DisplayText => Part.DisplayText;

        public bool IsCompleted
        {
            get => _isCompleted;
            private set => SetProperty(ref _isCompleted, value);
        }

        public bool IsSkipped
        {
            get => _isSkipped;
            private set => SetProperty(ref _isSkipped, value);
        }

        public ICommand CompleteCommand { get; }
        public ICommand SkipCommand { get; }
        public ICommand UndoCommand { get; }
        public ICommand ToggleCommand { get; }

        /// <summary>Copy the state from the route part. Returns true when something changed.</summary>
        public bool Refresh()
        {
            bool changed = false;

            if (_isCompleted != Part.IsCompleted)
            {
                IsCompleted = Part.IsCompleted;
                changed = true;
            }

            if (_isSkipped != Part.IsSkipped)
            {
                IsSkipped = Part.IsSkipped;
                changed = true;
            }

            return changed;
        }

        /// <summary>True when the search text appears in the name, type or coordinates.</summary>
        public bool Matches(string search)
            => Part.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
            || Part.Type.Contains(search, StringComparison.OrdinalIgnoreCase)
            || Part.Coordinates.Contains(search, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>One checkbox in the type filter.</summary>
    public sealed class TypeFilterOption(string name) : ObservableObject
    {
        private bool _isChecked;

        public string Name { get; } = name;

        public bool IsChecked
        {
            get => _isChecked;
            set => SetProperty(ref _isChecked, value);
        }
    }
}
