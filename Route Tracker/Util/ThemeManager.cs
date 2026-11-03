using System.Windows;
using RouteTracker.Models;

namespace RouteTracker.Util
{
    /// <summary>
    ///  Switches the color theme while the app is running by swapping the Palette.*.xaml dictionary.
    ///  Controls.xaml refers to the palette brushes with DynamicResource, so every open window updates at once.
    /// </summary>
    public static class ThemeManager
    {
        /// <summary>The theme that is currently applied.</summary>
        public static AppTheme Current { get; private set; } = AppTheme.Dark;

        /// <summary>True for themes with a dark background (used to pick the title bar color).</summary>
        public static bool IsDark => Current != AppTheme.Light;

        public static void Apply(AppTheme theme)
        {
            ResourceDictionary resources = Application.Current.Resources;
            var palette = new ResourceDictionary { Source = new Uri($"Themes/Palette.{theme}.xaml", UriKind.Relative) };

            // Replace the old palette in place so Controls.xaml keeps its position in the list.
            int index = -1;
            for (int i = 0; i < resources.MergedDictionaries.Count; i++)
            {
                if (resources.MergedDictionaries[i].Source?.OriginalString.Contains("Palette.") == true)
                {
                    index = i;
                    break;
                }
            }

            if (index >= 0)
                resources.MergedDictionaries[index] = palette;
            else
                resources.MergedDictionaries.Insert(0, palette);

            Current = theme;

            // The title bar is drawn by Windows, not by WPF, so it has to be told separately.
            foreach (Window window in Application.Current.Windows)
                DarkTitleBar.Apply(window);
        }
    }
}
