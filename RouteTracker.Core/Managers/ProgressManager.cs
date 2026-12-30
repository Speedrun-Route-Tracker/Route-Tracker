using System.Text.Json;
using Route_Plugin_Base;
using RouteTracker.Util;

namespace RouteTracker.Managers
{
    /// <summary>
    ///  Saves the changes the user made by hand (skipped and manually completed entries) so they survive closing
    ///  the app. Entries the game completed are not saved, the plugin works those out again by itself.
    ///  One file per plugin in the Progress folder.
    /// </summary>
    public sealed class ProgressManager(LoggingManager log)
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

        /// <summary>The state saved for one route entry.</summary>
        public sealed class SavedEntry
        {
            public string Key { get; set; } = string.Empty;
            public bool Skipped { get; set; }
            public bool Manual { get; set; }
        }

        private static string KeyOf(RoutePart part) => $"{part.Id}|{part.Name}|{part.Type}";

        private static string FileOf(string pluginName)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            string name = new([.. pluginName.Select(c => invalid.Contains(c) || c == ' ' ? '_' : c)]);
            return Path.Combine(AppPaths.ProgressDirectory, name + ".json");
        }

        /// <summary>Write the manual changes in <paramref name="route"/>. The caller must hold the plugin's route lock.</summary>
        public void Save(string pluginName, IReadOnlyList<RoutePart> route)
        {
            if (route.Count == 0)
                return;

            try
            {
                Directory.CreateDirectory(AppPaths.ProgressDirectory);
                List<SavedEntry> entries = [.. route
                    .Where(p => p.IsSkipped || p.IsManuallyCompleted)
                    .Select(p => new SavedEntry { Key = KeyOf(p), Skipped = p.IsSkipped, Manual = p.IsManuallyCompleted })];

                // Write to a temporary file first so a crash cannot leave a half written save.
                string file = FileOf(pluginName);
                string temp = file + ".tmp";
                File.WriteAllText(temp, JsonSerializer.Serialize(entries, JsonOptions));
                File.Move(temp, file, overwrite: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                log.Error("Could not save route progress.", ex);
            }
        }

        /// <summary>Put the saved manual changes back onto <paramref name="route"/>. The caller must hold the plugin's route lock.</summary>
        public void Load(string pluginName, IReadOnlyList<RoutePart> route)
        {
            string file = FileOf(pluginName);
            if (!File.Exists(file))
                return;

            try
            {
                Dictionary<string, SavedEntry> byKey = [];
                foreach (SavedEntry entry in JsonSerializer.Deserialize<List<SavedEntry>>(File.ReadAllText(file)) ?? [])
                    byKey[entry.Key] = entry;

                foreach (RoutePart part in route)
                {
                    if (!byKey.TryGetValue(KeyOf(part), out SavedEntry? state))
                        continue;

                    if (state.Skipped)
                        part.IsSkipped = true;

                    if (state.Manual)
                    {
                        part.IsManuallyCompleted = true;
                        part.IsCompleted = true;
                    }
                }
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
            {
                log.Warning($"Could not read {Path.GetFileName(file)}: {ex.Message}");
            }
        }
    }
}
