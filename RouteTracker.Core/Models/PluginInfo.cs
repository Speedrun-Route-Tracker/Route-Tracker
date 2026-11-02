using System.Text.Json.Serialization;

namespace RouteTracker.Models
{
    /// <summary>
    ///  A plugin that can be downloaded, as listed in the routes repository's <c>routes.json</c>.
    /// </summary>
    public class PluginInfo
    {
        /// <summary>Human readable name of the game this plugin connects to (e.g. Assassin's Creed 4: Black Flag).</summary>
        public string GameName { get; set; } = string.Empty;

        /// <summary>URL of the plugin's GitHub repository. Releases are downloaded from here.</summary>
        public string RepoUrl { get; set; } = string.Empty;

        /// <summary>
        ///  Latest version published on the repository. Read from the downloaded plugin dll's assembly metadata
        ///  (not from the json), so it is the plugin developer's job to bump it on every release.
        /// </summary>
        [JsonIgnore]
        public Version? LatestVersion { get; set; }

        /// <summary>Repository name, also used as the plugin's folder name.</summary>
        [JsonIgnore]
        public string PluginName => RepoUrl.Trim('/').Split('/').Last();

        /// <summary>File name of the plugin dll inside the release zip.</summary>
        [JsonIgnore]
        public string DllName => $"{PluginName}.dll";

        /// <summary>File name of the release zip.</summary>
        [JsonIgnore]
        public string ZipName => $"{PluginName}.zip";

        // Older releases were published as <name>_x64.zip / <name>_x32.zip with a matching dll. They are still
        // accepted so existing plugins keep installing, but new releases only need <name>.zip and <name>.dll.
        [JsonIgnore]
        internal string[] ZipNameCandidates => [ZipName, $"{PluginName}_x64.zip", $"{PluginName}_x32.zip"];

        [JsonIgnore]
        internal string[] DllNameCandidates => [DllName, $"{PluginName}_x64.dll", $"{PluginName}_x32.dll"];
    }
}
