using RouteTracker.Models;
using RouteTracker.Util;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace RouteTracker.Managers
{
    /// <summary>
    ///  Loads and saves <see cref="AppSettings"/> as settings.yaml next to the executable.
    /// </summary>
    public sealed class SettingsManager(LoggingManager log)
    {
        private readonly ISerializer _serializer = new SerializerBuilder()
            .ConfigureDefaultValuesHandling(DefaultValuesHandling.Preserve)
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .Build();

        private readonly IDeserializer _deserializer = new DeserializerBuilder()
            .IgnoreUnmatchedProperties()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .Build();

        public AppSettings Settings { get; private set; } = new();

        /// <summary>
        ///  Read the settings file. A missing file creates one with defaults. A damaged file is kept as
        ///  settings.yaml.bad and replaced with defaults instead of crashing the app.
        /// </summary>
        public void Load()
        {
            if (!File.Exists(AppPaths.SettingsFile))
            {
                Settings = CreateDefaults();
                Save();
                return;
            }

            try
            {
                Settings = _deserializer.Deserialize<AppSettings>(File.ReadAllText(AppPaths.SettingsFile)) ?? new AppSettings();
            }
            catch (Exception ex) when (ex is YamlDotNet.Core.YamlException or IOException or UnauthorizedAccessException)
            {
                log.Error("Could not read settings.yaml, using defaults.", ex);
                try { File.Copy(AppPaths.SettingsFile, AppPaths.SettingsFile + ".bad", overwrite: true); }
                catch (IOException) { }
                Settings = CreateDefaults();
            }
        }

        /// <summary>
        ///  Settings for a first run. Hotkeys are on (they only work while Route Tracker is focused) because they are the
        ///  way to complete, skip and undo entries by hand, which is how route files without a game connection are used.
        /// </summary>
        private static AppSettings CreateDefaults()
        {
            AppSettings settings = new();
            settings.Hotkeys.Enabled = true;
            settings.Hotkeys.SetBinding(HotkeyAction.CompleteEntry, "Ctrl+Shift+C");
            settings.Hotkeys.SetBinding(HotkeyAction.SkipEntry, "Ctrl+Shift+S");
            settings.Hotkeys.SetBinding(HotkeyAction.UndoEntry, "Ctrl+Shift+Z");
            settings.Hotkeys.SetBinding(HotkeyAction.ClearFilters, "Escape");
            return settings;
        }

        public void Save()
        {
            try
            {
                // Write to a temporary file first so a crash halfway through cannot leave a half written settings file.
                string temp = AppPaths.SettingsFile + ".tmp";
                File.WriteAllText(temp, _serializer.Serialize(Settings));
                File.Move(temp, AppPaths.SettingsFile, overwrite: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                log.Error("Could not save settings.yaml.", ex);
            }
        }
    }
}
