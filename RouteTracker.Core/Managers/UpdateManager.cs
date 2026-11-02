using System.Reflection;
using System.Text.Json;
using RouteTracker.Util;

namespace RouteTracker.Managers
{
    /// <summary>A newer release of Route Tracker than the one that is running.</summary>
    public sealed record UpdateInfo(Version Current, Version Latest, string ReleaseUrl);

    /// <summary>
    ///  Asks GitHub for the latest release. It only reports what it found; opening the release page is up to the caller.
    /// </summary>
    public sealed class UpdateManager(LoggingManager log)
    {
        private const string LatestReleaseApi = "https://api.github.com/repos/Speedrun-Route-Tracker/Route-Tracker/releases/latest";

        private static readonly HttpClient Http = CreateHttpClient();

        private static HttpClient CreateHttpClient()
        {
            HttpClient client = new() { Timeout = TimeSpan.FromSeconds(15) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("RouteTracker");
            client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            return client;
        }

        /// <summary>The version of the running application (the entry assembly, not this library).</summary>
        public static Version CurrentVersion
            => Assembly.GetEntryAssembly()?.GetName().Version ?? new Version(0, 0, 0);

        /// <summary>Returns the newer release, or null when up to date or when the check failed.</summary>
        public async Task<UpdateInfo?> CheckForUpdateAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                using Stream stream = await Http.GetStreamAsync(LatestReleaseApi, cancellationToken);
                using JsonDocument document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

                string tag = document.RootElement.GetProperty("tag_name").GetString() ?? string.Empty;
                string url = document.RootElement.TryGetProperty("html_url", out JsonElement html)
                    ? html.GetString() ?? Config.GithubRepoUrl
                    : Config.GithubRepoUrl;

                if (!Version.TryParse(tag.TrimStart('v', 'V'), out Version? latest))
                {
                    log.Warning($"Could not understand the latest release tag '{tag}'.");
                    return null;
                }

                return latest > CurrentVersion ? new UpdateInfo(CurrentVersion, latest, url) : null;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException)
            {
                log.Warning($"Update check failed: {ex.Message}");
                return null;
            }
        }
    }
}
