using System.Collections.ObjectModel;
using System.IO.Compression;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Route_Plugin_Base;
using RouteTracker.Models;
using RouteTracker.Util;

namespace RouteTracker.Managers
{
    public sealed record PluginOperationResult(bool Success, bool RestartRequired, string Message);

    /// <summary>
    ///  Finds, loads, downloads and removes game plugins. Installed plugins live in Plugins/&lt;name&gt;/&lt;name&gt;.dll
    ///  next to the executable.
    /// </summary>
    public sealed class PluginManager
    {
        private const string PluginListUrl = $"{Config.GithubRoutesRepoUrl}/raw/refs/heads/main/routes.json";
        private const string UninstallMarker = ".uninstall";

        private static readonly HttpClient Http = CreateHttpClient();
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly LoggingManager _log;
        private readonly Dictionary<IPluginBase, string> _directories = [];

        public PluginManager(LoggingManager log)
        {
            _log = log;
        }

        /// <summary>Plugins that are installed and loaded.</summary>
        public ObservableCollection<IPluginBase> Plugins { get; } = [];

        /// <summary>Plugins that can be downloaded. Filled by <see cref="RefreshAvailablePluginsAsync"/>.</summary>
        public ObservableCollection<PluginInfo> AvailablePlugins { get; } = [];

        /// <summary>The plugin that is currently running, if any.</summary>
        public IPluginBase? ActivePlugin { get; private set; }

        private static HttpClient CreateHttpClient()
        {
            HttpClient client = new() { Timeout = TimeSpan.FromSeconds(30) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("RouteTracker");
            return client;
        }

        #region Installed plugins

        /// <summary>Load every plugin found in the Plugins folder.</summary>
        public void LoadPlugins()
        {
            Plugins.Clear();
            _directories.Clear();

            string pluginsDirectory = AppPaths.PluginsDirectory;
            if (!Directory.Exists(pluginsDirectory))
            {
                Directory.CreateDirectory(pluginsDirectory);
                return;
            }

            foreach (string directory in Directory.GetDirectories(pluginsDirectory))
            {
                // A plugin that could not be deleted while the app was running (its dll was locked) is removed now.
                if (File.Exists(Path.Combine(directory, UninstallMarker)))
                {
                    try
                    {
                        Directory.Delete(directory, recursive: true);
                        continue;
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                        _log.Warning($"Could not finish uninstalling {Path.GetFileName(directory)}: {ex.Message}");
                        continue;
                    }
                }

                string? dll = FindPluginDll(directory);
                if (dll == null)
                {
                    _log.Warning($"No plugin dll found in {directory}.");
                    continue;
                }

                LoadPlugin(dll);
            }

            _log.Info($"Loaded {Plugins.Count} installed plugin(s).");
        }

        // Plugin dlls are named <name>.dll (old releases used <name>_x64.dll / <name>_x32.dll, which still load).
        private static string? FindPluginDll(string directory)
        {
            string name = Path.GetFileName(directory);
            return new[] { $"{name}.dll", $"{name}_x64.dll", $"{name}_x32.dll" }
                .Select(file => Path.Combine(directory, file))
                .FirstOrDefault(File.Exists);
        }

        /// <summary>Add a plugin that is created by the app itself (like a route file) instead of loaded from a dll.</summary>
        public void AddBuiltIn(IPluginBase plugin)
        {
            plugin.LogMessage += (_, message) => _log.Info($"[{plugin.Name}] {message}");
            Plugins.Add(plugin);
        }

        /// <summary>Load the plugin in a single dll. Returns null (and logs why) when it is not a valid plugin.</summary>
        public IPluginBase? LoadPlugin(string filePath)
        {
            try
            {
                Assembly assembly = Assembly.LoadFrom(filePath);
                Type? type = assembly.GetTypes().FirstOrDefault(t => typeof(IPluginBase).IsAssignableFrom(t) && !t.IsAbstract);
                if (type == null)
                {
                    _log.Warning($"{Path.GetFileName(filePath)} does not contain a plugin.");
                    return null;
                }

                IPluginBase plugin = (IPluginBase)Activator.CreateInstance(type)!;
                if (Plugins.Any(p => p.Name == plugin.Name))
                {
                    _log.Warning($"A plugin named '{plugin.Name}' is already loaded, skipping {Path.GetFileName(filePath)}.");
                    return null;
                }

                plugin.LogMessage += (_, message) => _log.Info($"[{plugin.Name}] {message}");
                _directories[plugin] = Path.GetDirectoryName(filePath)!;
                Plugins.Add(plugin);
                return plugin;
            }
            catch (Exception ex)
            {
                _log.Error($"Failed to load plugin from {filePath}.", ex);
                return null;
            }
        }

        /// <summary>
        ///  Make <paramref name="plugin"/> the active plugin: shuts down the current one and initializes the new one.
        ///  Returns false (leaving no plugin active) when the new plugin fails to initialize.
        /// </summary>
        public bool SetActivePlugin(IPluginBase? plugin)
        {
            if (plugin == ActivePlugin)
                return true;

            if (ActivePlugin != null)
            {
                try
                {
                    lock (ActivePlugin.RouteLock)
                        ActivePlugin.Shutdown();
                }
                catch (Exception ex)
                {
                    _log.Error($"Plugin '{ActivePlugin.Name}' failed to shut down.", ex);
                }
                ActivePlugin = null;
            }

            if (plugin == null)
                return true;

            try
            {
                lock (plugin.RouteLock)
                {
                    plugin.Initialize();
                    EnsureIds(plugin.Route);
                }
                ActivePlugin = plugin;
                return true;
            }
            catch (Exception ex)
            {
                _log.Error($"Plugin '{plugin.Name}' failed to initialize.", ex);
                return false;
            }
        }

        // Undo picks the last entry by id, so every part needs one. Plugins that do not number their route get 1..n.
        private static void EnsureIds(List<RoutePart> route)
        {
            if (route.Any(p => p.Id == 0))
            {
                for (int i = 0; i < route.Count; i++)
                    route[i].Id = i + 1;
            }
        }

        /// <summary>
        ///  Remove an installed plugin. If its dll is locked because it is loaded, the folder is deleted
        ///  the next time the app starts.
        /// </summary>
        public PluginOperationResult Uninstall(IPluginBase plugin)
        {
            if (plugin == ActivePlugin)
                SetActivePlugin(null);

            Plugins.Remove(plugin);

            if (!_directories.Remove(plugin, out string? directory) || !Directory.Exists(directory))
                return new PluginOperationResult(true, false, $"{plugin.Name} was removed.");

            try
            {
                Directory.Delete(directory, recursive: true);
                return new PluginOperationResult(true, false, $"{plugin.Name} was uninstalled.");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                File.WriteAllText(Path.Combine(directory, UninstallMarker), string.Empty);
                _log.Warning($"Plugin folder {directory} is in use, it will be deleted on the next start.");
                return new PluginOperationResult(true, true, $"{plugin.Name} will be fully removed the next time Route Tracker starts.");
            }
        }

        #endregion

        #region Downloadable plugins

        /// <summary>
        ///  Download the list of available plugins and look up the latest version of each.
        /// </summary>
        public async Task RefreshAvailablePluginsAsync(CancellationToken cancellationToken = default)
        {
            AvailablePlugins.Clear();

            string json = await Http.GetStringAsync(PluginListUrl, cancellationToken);
            List<PluginInfo> plugins = JsonSerializer.Deserialize<List<PluginInfo>>(json, JsonOptions) ?? [];

            foreach (PluginInfo info in plugins)
            {
                try
                {
                    byte[] zip = await DownloadPluginAsync(info, cancellationToken);
                    info.LatestVersion = ReadPluginVersion(zip, info);
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidDataException)
                {
                    if (cancellationToken.IsCancellationRequested)
                        throw;
                    _log.Warning($"Could not check the latest version of {info.GameName}: {ex.Message}");
                }

                AvailablePlugins.Add(info);
            }
        }

        /// <summary>Download a plugin's release zip and install (or update) it.</summary>
        public async Task<PluginOperationResult> InstallAsync(PluginInfo info, CancellationToken cancellationToken = default)
        {
            try
            {
                byte[] zip = await DownloadPluginAsync(info, cancellationToken);
                using ZipArchive archive = new(new MemoryStream(zip));
                string? dllName = info.DllNameCandidates.FirstOrDefault(name => archive.GetEntry(name) != null);
                if (dllName == null)
                    return new PluginOperationResult(false, false, $"{info.GameName}: the download does not contain {info.DllName}.");

                string directory = Path.Combine(AppPaths.PluginsDirectory, info.PluginName);
                Directory.CreateDirectory(directory);
                // Cancel a pending uninstall if the user installs the plugin again.
                File.Delete(Path.Combine(directory, UninstallMarker));
                archive.ExtractToDirectory(directory, overwriteFiles: true);

                // A plugin with this name is already loaded: the new dll only takes effect after a restart.
                if (_directories.ContainsValue(directory))
                    return new PluginOperationResult(true, true, $"{info.GameName} was updated. Restart Route Tracker to use the new version.");

                IPluginBase? plugin = LoadPlugin(Path.Combine(directory, dllName));
                return plugin != null
                    ? new PluginOperationResult(true, false, $"{info.GameName} was installed.")
                    : new PluginOperationResult(false, false, $"{info.GameName} was downloaded but could not be loaded. See the log for details.");
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidDataException or IOException or UnauthorizedAccessException)
            {
                _log.Error($"Failed to install plugin {info.GameName}.", ex);
                return new PluginOperationResult(false, false, $"Could not install {info.GameName}: {ex.Message}");
            }
        }

        private static async Task<byte[]> DownloadPluginAsync(PluginInfo info, CancellationToken cancellationToken)
        {
            HttpRequestException? last = null;
            foreach (string zipName in info.ZipNameCandidates)
            {
                string url = $"{info.RepoUrl.TrimEnd('/')}/releases/latest/download/{zipName}";
                try
                {
                    return await Http.GetByteArrayAsync(url, cancellationToken);
                }
                catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    last = ex; // no asset with this name, try the next naming style
                }
            }

            throw last ?? new HttpRequestException($"No release zip found for {info.PluginName}.");
        }

        // Reads the version from the dll's metadata without loading it into the app.
        private static Version? ReadPluginVersion(byte[] zip, PluginInfo info)
        {
            using ZipArchive archive = new(new MemoryStream(zip));
            ZipArchiveEntry? entry = info.DllNameCandidates.Select(archive.GetEntry).FirstOrDefault(e => e != null);
            if (entry == null)
                return null;

            string temp = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.dll");
            try
            {
                entry.ExtractToFile(temp);
                return AssemblyName.GetAssemblyName(temp).Version;
            }
            finally
            {
                try { File.Delete(temp); }
                catch (IOException) { }
            }
        }

        #endregion
    }
}
