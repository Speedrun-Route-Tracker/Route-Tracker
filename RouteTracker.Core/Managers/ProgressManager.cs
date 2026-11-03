using System.Text.Json;
using Route_Plugin_Base;
using RouteTracker.Util;

namespace RouteTracker.Managers
{
    /// <summary>
    ///  Saves which route entries are completed or skipped so progress survives closing the app.
    ///  One file per plugin in the Progress folder, plus a ring of up to ten older copies as a safety net.
    /// </summary>
    public sealed class ProgressManager(LoggingManager log)
    {
        private const int BackupSlots = 10;
        private static readonly TimeSpan BackupInterval = TimeSpan.FromMinutes(5);
        private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

        private DateTime _lastBackupUtc = DateTime.MinValue;

        /// <summary>The state saved for one route entry.</summary>
        public sealed class SavedEntry
        {
            public string Key { get; set; } = string.Empty;
            public bool Completed { get; set; }
            public bool Skipped { get; set; }
            public bool Manual { get; set; }
        }

        private static string KeyOf(RoutePart part) => $"{part.Id}|{part.Name}|{part.Type}";

        private static string FilePrefix(string pluginName)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            return new string([.. pluginName.Select(c => invalid.Contains(c) || c == ' ' ? '_' : c)]);
        }

        private static string MainFile(string pluginName) => Path.Combine(AppPaths.ProgressDirectory, FilePrefix(pluginName) + ".json");
        private static string BackupFile(string pluginName, int slot) => Path.Combine(AppPaths.ProgressDirectory, $"{FilePrefix(pluginName)}.backup{slot}.json");

        /// <summary>Write the current state of <paramref name="route"/>. The caller must hold the plugin's route lock.</summary>
        public void Save(string pluginName, IReadOnlyList<RoutePart> route)
        {
            if (route.Count == 0)
                return;

            try
            {
                Directory.CreateDirectory(AppPaths.ProgressDirectory);
                List<SavedEntry> entries = [.. route.Select(p => new SavedEntry
                {
                    Key = KeyOf(p),
                    Completed = p.IsCompleted,
                    Skipped = p.IsSkipped,
                    Manual = p.IsManuallyCompleted
                })];

                string main = MainFile(pluginName);
                RotateBackup(pluginName, main);

                string temp = main + ".tmp";
                File.WriteAllText(temp, JsonSerializer.Serialize(entries, JsonOptions));
                File.Move(temp, main, overwrite: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                log.Error("Could not save route progress.", ex);
            }
        }

        /// <summary>
        ///  Restore saved state onto <paramref name="route"/>. Tries the main file first and then the backups,
        ///  newest first. Returns false when nothing could be restored. The caller must hold the plugin's route lock.
        /// </summary>
        public bool Load(string pluginName, IReadOnlyList<RoutePart> route)
        {
            List<string> candidates = [MainFile(pluginName)];
            candidates.AddRange(Enumerable.Range(1, BackupSlots)
                .Select(slot => BackupFile(pluginName, slot))
                .Where(File.Exists)
                .OrderByDescending(File.GetLastWriteTimeUtc));

            foreach (string path in candidates)
            {
                if (!File.Exists(path))
                    continue;

                try
                {
                    List<SavedEntry>? saved = JsonSerializer.Deserialize<List<SavedEntry>>(File.ReadAllText(path));
                    if (saved == null || saved.Count == 0)
                        continue;

                    Dictionary<string, SavedEntry> byKey = [];
                    foreach (SavedEntry entry in saved)
                        byKey[entry.Key] = entry;

                    foreach (RoutePart part in route)
                    {
                        if (byKey.TryGetValue(KeyOf(part), out SavedEntry? state))
                        {
                            part.IsCompleted = state.Completed;
                            part.IsSkipped = state.Skipped;
                            part.IsManuallyCompleted = state.Manual;
                        }
                    }

                    log.Info($"Restored route progress from {Path.GetFileName(path)}.");
                    return true;
                }
                catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
                {
                    log.Warning($"Could not read {Path.GetFileName(path)}: {ex.Message}");
                }
            }

            return false;
        }

        /// <summary>Forget saved progress for a plugin, including backups.</summary>
        public void Delete(string pluginName)
        {
            try
            {
                File.Delete(MainFile(pluginName));
                for (int slot = 1; slot <= BackupSlots; slot++)
                    File.Delete(BackupFile(pluginName, slot));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                log.Warning($"Could not delete saved progress: {ex.Message}");
            }
        }

        // Copies the current main file into the next backup slot, at most once every few minutes,
        // so the ten backups cover a useful stretch of time instead of the last ten clicks.
        private void RotateBackup(string pluginName, string mainFile)
        {
            if (!File.Exists(mainFile) || DateTime.UtcNow - _lastBackupUtc < BackupInterval)
                return;

            int slot = 1;
            DateTime oldest = DateTime.MaxValue;
            for (int i = 1; i <= BackupSlots; i++)
            {
                string path = BackupFile(pluginName, i);
                if (!File.Exists(path))
                {
                    slot = i;
                    break;
                }

                DateTime written = File.GetLastWriteTimeUtc(path);
                if (written < oldest)
                {
                    oldest = written;
                    slot = i;
                }
            }

            File.Copy(mainFile, BackupFile(pluginName, slot), overwrite: true);
            _lastBackupUtc = DateTime.UtcNow;
        }
    }
}
