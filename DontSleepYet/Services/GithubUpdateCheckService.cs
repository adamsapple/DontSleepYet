using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using DontSleepYet.Contracts.Services;
using DontSleepYet.Helpers;
using Microsoft.Extensions.Options;
using Windows.ApplicationModel;

namespace DontSleepYet.Services;

public class GithubUpdateCheckService : IUpdateCheckService
{
    private static readonly HttpClient Client = new();
    private readonly GithubBaseOption baseOption;

    public DateTime LastCheckedAt { get; private set; } = DateTime.MinValue;
    public DateTime NextCheckAt => LastCheckedAt + CheckPeriod;
    public TimeSpan CheckPeriod { get; set; } = TimeSpan.FromDays(1);

    public GithubUpdateCheckService(IOptions<GithubBaseOption> baseOption)
    {
        this.baseOption = baseOption?.Value ?? throw new ArgumentNullException(nameof(baseOption));
    }

    public async Task<UpdateCheckData> CheckUpdateAsync()
    {
        try
        {
            var url = new Uri($"{baseOption.ApiUrl}/repos/{baseOption.User}/{baseOption.Repository}/releases/latest");
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            baseOption.AddHeader(request);
            using var response = await Client.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                Debug.WriteLine($"GitHub release check failed: {response.StatusCode}");
                return Failed();
            }

            var json = await response.Content.ReadAsStringAsync();
            var release = JsonSerializer.Deserialize<GithubReleaseData>(json);
            if (release?.TagName is null || !TryParseVersion(release.TagName, out var latest))
            {
                Debug.WriteLine("GitHub release tag is missing or unsupported.");
                return Failed();
            }

            var current = GetVersion();
            var isAvailable = latest > NormalizeVersion(current);
            var expectedName = $"{baseOption.Repository}.{release.TagName}.zip";
            var asset = release.Assets?.FirstOrDefault(a =>
                string.Equals(a.Name, expectedName, StringComparison.OrdinalIgnoreCase));
            var archiveUrl = Uri.TryCreate(asset?.BrowserDownloadUrl, UriKind.Absolute, out var archive)
                && archive.Scheme == Uri.UriSchemeHttps ? archive : null;
            var infoUrl = Uri.TryCreate(release.HtmlUrl, UriKind.Absolute, out var info) ? info : null;

            LastCheckedAt = DateTime.Now;
            return new UpdateCheckData(true, isAvailable, release.TagName, release.PublishedAt,
                release.Body, infoUrl, archiveUrl);
        }
        catch (HttpRequestException ex)
        {
            Debug.WriteLine(ex);
            return Failed();
        }
        catch (TaskCanceledException ex)
        {
            Debug.WriteLine(ex);
            return Failed();
        }
        catch (JsonException ex)
        {
            Debug.WriteLine(ex);
            return Failed();
        }
    }

    internal static bool TryParseVersion(string tag, out Version version)
    {
        version = new Version(0, 0, 0, 0);
        var value = tag.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? tag[1..] : tag;
        if (!Version.TryParse(value, out var parsed))
        {
            return false;
        }
        version = NormalizeVersion(parsed);
        return true;
    }

    private static Version NormalizeVersion(Version version) =>
        new(version.Major, version.Minor, Math.Max(0, version.Build), Math.Max(0, version.Revision));

    private static UpdateCheckData Failed() => new(false, false, null, DateTimeOffset.MinValue, null, null, null);

    private static Version GetVersion()
    {
        if (RuntimeHelper.IsMSIX)
        {
            var version = Package.Current.Id.Version;
            return new Version(version.Major, version.Minor, version.Build, version.Revision);
        }
        return System.Reflection.Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0, 0);
    }
}

public class GithubBaseOption
{
    public required string User { get; set; }
    public required string Repository { get; set; }
    public string? ApiUrl { get; set; } = "https://api.github.com";

    public void AddHeader(HttpRequestMessage request)
    {
        request.Headers.Add("Accept", "application/vnd.github.v3+json");
        request.Headers.Add("User-Agent", Repository);
    }
}

internal class GithubReleaseData
{
    [JsonPropertyName("tag_name")]
    public string? TagName { get; set; }
    [JsonPropertyName("body")]
    public string? Body { get; set; }
    [JsonPropertyName("html_url")]
    public string? HtmlUrl { get; set; }
    [JsonPropertyName("published_at")]
    public DateTimeOffset PublishedAt { get; set; }
    [JsonPropertyName("assets")]
    public List<GithubReleaseAssetData>? Assets { get; set; }
}

internal class GithubReleaseAssetData
{
    [JsonPropertyName("browser_download_url")]
    public string? BrowserDownloadUrl { get; set; }
    [JsonPropertyName("name")]
    public string? Name { get; set; }
}
