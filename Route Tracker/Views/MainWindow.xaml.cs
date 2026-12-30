using System.Windows;
using System.Windows.Input;
using RouteTracker.Managers;
using RouteTracker.Util;
using RouteTracker.ViewModels;

namespace RouteTracker.Views
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _viewModel;
        private readonly HotkeyService _hotkeys;

        public MainWindow(MainViewModel viewModel, LoggingManager log)
        {
            InitializeComponent();
            DarkTitleBar.Apply(this);

            _viewModel = viewModel;
            DataContext = viewModel;

            _hotkeys = new HotkeyService(this, viewModel, log.Warning);
            SourceInitialized += (_, _) => _hotkeys.Attach();

            // Deferred until the list has been laid out, so it also works while a route is still loading at startup.
            viewModel.ScrollToItemRequested += (_, item) =>
                Dispatcher.BeginInvoke(new Action(() => ScrollItemToTop(item)), System.Windows.Threading.DispatcherPriority.Loaded);

            Width = viewModel.WindowWidth;
            Height = viewModel.WindowHeight;
            ApplyFrame();
            viewModel.WindowSizeRequested += (_, _) =>
            {
                WindowState = WindowState.Normal;
                Width = viewModel.WindowWidth;
                Height = viewModel.WindowHeight;
            };
            viewModel.WindowSizeNeeded += (_, _) =>
            {
                if (WindowState == WindowState.Normal)
                    viewModel.RememberWindowSize(ActualWidth, ActualHeight);
            };
            viewModel.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(MainViewModel.IsSlimWindow))
                    ApplyFrame();
            };

            Loaded += async (_, _) => await viewModel.InitializeAsync();
            Closing += (_, _) =>
            {
                if (WindowState == WindowState.Normal)
                    viewModel.RememberWindowSize(ActualWidth, ActualHeight);
                _hotkeys.Dispose();
                viewModel.Shutdown();
            };
            Closed += (_, _) => viewModel.Dispose();
        }

        // ScrollIntoView only makes an item visible, wherever it lands. Jumping to the end first puts the item above the
        // visible part, and ScrollIntoView then lines it up with the top of the list.
        private void ScrollItemToTop(RouteItemViewModel item)
        {
            if (RouteList.Items.Count == 0)
                return;

            RouteList.ScrollIntoView(RouteList.Items[RouteList.Items.Count - 1]);
            RouteList.UpdateLayout();
            RouteList.ScrollIntoView(item);
        }

        private void ApplyFrame()
        {
            WindowStyle = _viewModel.IsSlimWindow ? WindowStyle.ToolWindow : WindowStyle.SingleBorderWindow;
            if (new System.Windows.Interop.WindowInteropHelper(this).Handle != IntPtr.Zero)
                DarkTitleBar.Apply(this);
            var version = UpdateManager.CurrentVersion;
            Title = $"Speedrun Route Tracker v{version.Major}.{version.Minor}.{Math.Max(version.Build, 0)}";
        }

        // Remember a search when the user confirms it, not on every keystroke.
        private void SearchBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                _viewModel.CommitSearch();
                RouteList.Focus();
                e.Handled = true;
            }
        }

        // Dropping a .tsv / .csv file on the window opens it as a route.
        private void Window_DragOver(object sender, DragEventArgs e)
        {
            e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        }

        private async void Window_Drop(object sender, DragEventArgs e)
        {
            if (e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } files)
                await _viewModel.LoadRouteFileAsync(files[0], showErrors: true);
        }

        private void SearchBox_LostFocus(object sender, RoutedEventArgs e) => _viewModel.CommitSearch();

        private void HistoryList_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (HistoryList.SelectedItem is not string term)
                return;

            _viewModel.SearchText = term;
            _viewModel.CommitSearch();
            HistoryToggle.IsChecked = false;
            HistoryList.SelectedItem = null;
        }
    }
}
