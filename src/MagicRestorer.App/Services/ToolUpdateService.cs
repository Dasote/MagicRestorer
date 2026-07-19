using MagicRestorer.Models;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace MagicRestorer.Services;

public sealed partial class ToolUpdateService
{
    private const string RealEsrganInstalled = "v0.2.0 (20220424)";
    private const string RifeInstalled = "20221029";
    private readonly ToolLocator _toolLocator;
    private readonly HttpClient _httpClient;

    public ToolUpdateService(ToolLocator toolLocator, HttpMessageHandler? handler = null)
    {
        _toolLocator = toolLocator;
        _httpClient = handler is null ? new HttpClient() : new HttpClient(handler);
        _httpClient.Timeout = TimeSpan.FromSeconds(10);
        _httpClient.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("MagicRestorer", "0.4.4"));
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
    }

    public async Task<ToolUpdateReport> CheckAsync(CancellationToken cancellationToken)
    {
        var tools = _toolLocator.ResolveAll();
        var ffmpegInstalled = await DetectFfmpegVersionAsync(tools.Ffmpeg, cancellationToken);
        var tasks = new[]
        {
            CheckFfmpegAsync(ffmpegInstalled, cancellationToken),
            CheckGitHubReleaseAsync("Real-ESRGAN ncnn Vulkan", RealEsrganInstalled, "v0.2.0",
                "https://api.github.com/repos/xinntao/Real-ESRGAN-ncnn-vulkan/releases/latest",
                "https://github.com/xinntao/Real-ESRGAN-ncnn-vulkan/releases", cancellationToken),
            CheckGitHubReleaseAsync("RIFE ncnn Vulkan", RifeInstalled, "20221029",
                "https://api.github.com/repos/nihui/rife-ncnn-vulkan/releases/latest",
                "https://github.com/nihui/rife-ncnn-vulkan/releases", cancellationToken)
        };
        return new ToolUpdateReport(DateTimeOffset.Now, await Task.WhenAll(tasks));
    }

    private async Task<ToolUpdateResult> CheckFfmpegAsync(string installed, CancellationToken cancellationToken)
    {
        const string source = "https://ffmpeg.org/releases/";
        try
        {
            var html = await _httpClient.GetStringAsync(source, cancellationToken);
            var versions = FfmpegArchiveRegex().Matches(html)
                .Select(x => x.Groups[1].Value)
                .Distinct()
                .Select(x => Version.TryParse(x, out var value) ? (Text: x, Value: value) : default)
                .Where(x => x.Value is not null)
                .OrderByDescending(x => x.Value)
                .ToArray();
            if (versions.Length == 0)
                return Error("FFmpeg", installed, source, LocalizationService.T("FfmpegReleaseUnknown"));
            var latest = versions[0].Text;
            if (!Version.TryParse(installed, out var current))
            {
                return new ToolUpdateResult("FFmpeg", installed, latest, ToolUpdateState.Unknown, source,
                    LocalizationService.T("InstalledVersionUnknown"));
            }
            var update = versions[0].Value! > current;
            return new ToolUpdateResult("FFmpeg", installed, latest,
                update ? ToolUpdateState.UpdateAvailable : ToolUpdateState.Current, source,
                update ? LocalizationService.T("StableUpdateAvailable") : LocalizationService.T("StableCurrent"));
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return Error("FFmpeg", installed, source, LocalizationService.T("UpdateConnectFailed"));
        }
    }

    private async Task<ToolUpdateResult> CheckGitHubReleaseAsync(
        string name, string installedDisplay, string installedTag, string apiUrl, string sourceUrl,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _httpClient.GetAsync(apiUrl, cancellationToken);
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            var latest = json.RootElement.GetProperty("tag_name").GetString();
            if (string.IsNullOrWhiteSpace(latest))
                return Error(name, installedDisplay, sourceUrl, LocalizationService.T("ReleaseTagFailed"));
            var update = !NormalizeTag(latest).Equals(NormalizeTag(installedTag), StringComparison.OrdinalIgnoreCase);
            return new ToolUpdateResult(name, installedDisplay, latest,
                update ? ToolUpdateState.UpdateAvailable : ToolUpdateState.Current, sourceUrl,
                update ? LocalizationService.T("ReleaseAvailable") : LocalizationService.T("LatestRelease"));
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException)
        {
            return Error(name, installedDisplay, sourceUrl, LocalizationService.T("ReleaseParseFailed"));
        }
    }

    private static async Task<string> DetectFfmpegVersionAsync(string? executable, CancellationToken cancellationToken)
    {
        if (executable is not { Length: > 0 } || !File.Exists(executable)) return LocalizationService.T("NotDetected");
        try
        {
            var info = new ProcessStartInfo(executable)
            {
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true
            };
            info.ArgumentList.Add("-version");
            using var process = Process.Start(info);
            if (process is null) return LocalizationService.T("Unknown");
            var firstLine = await process.StandardOutput.ReadLineAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);
            var match = FfmpegVersionRegex().Match(firstLine ?? string.Empty);
            return match.Success ? match.Groups[1].Value : LocalizationService.T("Unknown");
        }
        catch { return LocalizationService.T("Unknown"); }
    }

    private static string NormalizeTag(string value) => value.Trim().TrimStart('v', 'V');
    private static ToolUpdateResult Error(string name, string installed, string source, string message)
        => new(name, installed, null, ToolUpdateState.Error, source, message);

    [GeneratedRegex(@"ffmpeg-(\d+\.\d+(?:\.\d+)?)\.tar\.xz", RegexOptions.IgnoreCase)]
    private static partial Regex FfmpegArchiveRegex();
    [GeneratedRegex(@"ffmpeg version\s+(?:n-\d+-)?(\d+\.\d+(?:\.\d+)?)", RegexOptions.IgnoreCase)]
    private static partial Regex FfmpegVersionRegex();
}
