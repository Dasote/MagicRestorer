using MagicRestorer.Models;
using MagicRestorer.Services;
using System.Net;
using System.Net.Http;

var service = new OutputPlanningService();
var passed = 0;

DisplayInfo Display(int width, int height, double hz = 60, double dpi = 100) => new()
{
    Id = $"{width}x{height}-{hz}", DeviceName = "test", DisplayName = "Test",
    PixelWidth = width, PixelHeight = height, RefreshRate = hz, ScalePercent = dpi,
    WorkAreaWidth = width, WorkAreaHeight = Math.Max(2, height - 40), IsPrimary = true
};
VideoMetadata Video(int width, int height, double fps) => new()
{
    Width = width, Height = height, FramesPerSecond = fps,
    DurationSeconds = 10, EstimatedFrameCount = (long)Math.Round(fps * 10), FieldOrder = "progressive"
};
VideoJobSettings Settings(OutputResolutionMode resolution = OutputResolutionMode.Monitor,
    FrameRateMode fps = FrameRateMode.Target60, AspectRatioMode aspect = AspectRatioMode.Fit) => new()
{
    InputPath = "input.mp4", OutputPath = "output.mp4", OutputResolution = resolution,
    FrameRateMode = fps, AspectRatioMode = aspect, MonitorWidth = 1920, MonitorHeight = 1080,
    CustomWidth = 1000, CustomHeight = 1000, CustomFramesPerSecond = 75
};
void Check(bool condition, string name)
{
    if (!condition) throw new Exception("FAILED: " + name);
    Console.WriteLine("PASS: " + name); passed++;
}

foreach (var (w, h, dpi) in new[] { (1920, 1080, 100d), (2560, 1440, 125d), (3840, 2160, 150d) })
{
    var plan = service.CreatePlan(Video(1280, 720, 30), Display(w, h, 60, dpi), Settings());
    Check(plan.OutputWidth == w && plan.OutputHeight == h, $"monitor {w}x{h} DPI {dpi}");
}

var portrait = service.CreatePlan(Video(1080, 1920, 30), Display(1440, 2560), Settings());
Check(portrait.OutputWidth == 1440 && portrait.OutputHeight == 2560, "portrait monitor");

foreach (var (w, h, expectedW, expectedH) in new[]
{
    (640, 480, 1440, 1080), (1080, 1920, 608, 1080), (2560, 1080, 1920, 810), (1920, 1080, 1920, 1080)
})
{
    var plan = service.CreatePlan(Video(w, h, 30), Display(1920, 1080), Settings());
    Check(plan.OutputWidth == expectedW && plan.OutputHeight == expectedH, $"aspect {w}x{h}");
    Check(plan.OutputWidth % 2 == 0 && plan.OutputHeight % 2 == 0, $"even {w}x{h}");
}

var pad = service.CreatePlan(Video(640, 480, 30), Display(1920, 1080), Settings(aspect: AspectRatioMode.Pad));
Check(pad.OutputWidth == 1920 && pad.OutputHeight == 1080 && pad.VideoFilter.Contains("pad="), "pad filter");
var crop = service.CreatePlan(Video(640, 480, 30), Display(1920, 1080), Settings(aspect: AspectRatioMode.Crop));
Check(crop.VideoFilter.Contains("crop="), "crop filter");

foreach (var fps in new[] { 24d, 29.97, 30d })
    Check(service.Recommend(Video(1280, 720, fps), Display(2560, 1440), UpscaleModelPreset.General).FrameRateMode == FrameRateMode.Target60, $"recommend 60 for {fps}");
foreach (var fps in new[] { 59.94, 60d })
    Check(service.Recommend(Video(1280, 720, fps), Display(2560, 1440), UpscaleModelPreset.General).FrameRateMode == FrameRateMode.Keep, $"keep {fps}");
Check(service.Recommend(Video(1920, 1080, 30), Display(2560, 1440, 120), UpscaleModelPreset.Game).FrameRateMode == FrameRateMode.Target120, "game 120Hz");

var fps90 = service.CreatePlan(Video(1920, 1080, 29.97), Display(2560, 1440), Settings(fps: FrameRateMode.Target90));
Check(fps90.NeedsInterpolation && fps90.TargetFrameCount == 901, "actual RIFE target 90fps");
var custom = service.CreatePlan(Video(1920, 1080, 60), Display(1920, 1080), Settings(OutputResolutionMode.Custom, FrameRateMode.Custom));
Check(custom.OutputWidth == 1000 && custom.OutputHeight == 562 && custom.OutputFramesPerSecond == 75, "custom resolution/fps");

Check((int)FrameRateMode.Keep == 0 && (int)FrameRateMode.Double == 1, "legacy FPS enum values");
Check((int)OutputResolutionMode.Original == 0 && (int)OutputResolutionMode.Scale4x == 5, "legacy resolution enum values");

var settingsPath = Path.Combine(Environment.CurrentDirectory, "artifacts", "performance", "monitor-settings-test.json");
var settingsService = new UserSettingsService(settingsPath);
settingsService.Save(new UserSettings
{
    SelectedDisplayId = "disconnected-monitor", OutputResolution = OutputResolutionMode.UltraHd,
    FrameRateMode = FrameRateMode.Target90, AspectRatioMode = AspectRatioMode.Pad,
    CustomWidth = 2222, CustomHeight = 1110, CustomFramesPerSecond = 75,
    AutoApplyRecommendations = false, ProtectSceneChanges = false,
    WorkspaceRootPath = @"D:\MagicRestorer-Temp",
    QualityPreset = QualityPreset.Highest,
    PerformancePreset = PerformancePreset.Fast,
    Language = LocalizationService.English
});
var loaded = settingsService.Load();
Check(loaded.SelectedDisplayId == "disconnected-monitor" && loaded.FrameRateMode == FrameRateMode.Target90 &&
      loaded.CustomWidth == 2222 && loaded.WorkspaceRootPath == @"D:\MagicRestorer-Temp" &&
      loaded.QualityPreset == QualityPreset.Highest && loaded.PerformancePreset == PerformancePreset.Fast &&
      loaded.Language == LocalizationService.English,
    "settings round-trip");
var bootstrapDirectory = Path.Combine(Environment.CurrentDirectory, "artifacts", "performance", "installer-defaults-test");
Directory.CreateDirectory(bootstrapDirectory);
File.WriteAllText(Path.Combine(bootstrapDirectory, "installer-default-language.txt"), LocalizationService.English);
File.WriteAllText(Path.Combine(bootstrapDirectory, "installer-default-workspace.txt"), @"D:\MagicRestorer-Installer-Temp");
var bootstrapSettings = new UserSettingsService(
    Path.Combine(bootstrapDirectory, "missing-settings.json"), bootstrapDirectory).Load();
Check(bootstrapSettings.Language == LocalizationService.English &&
      bootstrapSettings.WorkspaceRootPath == @"D:\MagicRestorer-Installer-Temp",
    "installer defaults bootstrap");
LocalizationService.Apply(LocalizationService.English);
Check(LocalizationService.T("ProcessingComplete") == "Processing is complete." &&
      Video(1920, 1080, 30).ToDisplayString().Contains("frames", StringComparison.Ordinal),
    "English localization");
LocalizationService.Apply(LocalizationService.Japanese);
Check(LocalizationService.T("ProcessingComplete") == "処理が完了しました。" &&
      Video(1920, 1080, 30).ToDisplayString().Contains("フレーム", StringComparison.Ordinal),
    "Japanese localization");
var available = new[] { Display(1920, 1080), Display(2560, 1440) };
var fallback = available.FirstOrDefault(x => x.Id == loaded.SelectedDisplayId) ?? available.First(x => x.IsPrimary);
Check(fallback.PixelWidth == 1920, "disconnected monitor fallback to primary");

var sceneProtection = new SceneChangeProtectionService();
var sceneTimes = sceneProtection.ParseSceneChangeTimes(
    "[Parsed_scdet_0] lavfi.scd.score: 15.625, lavfi.scd.time: 1\n" +
    "[Parsed_scdet_0] lavfi.scd.score: 18.000, lavfi.scd.time: 2.5");
Check(sceneTimes.SequenceEqual(new[] { 1d, 2.5d }), "scene-change log parsing");
var replacements = sceneProtection.BuildReplacementMap(20, 40, new[] { 1d }, 2d);
Check(replacements.Count == 2 && replacements[19] == 9 && replacements[20] == 10,
    "scene-change interpolation replacement map");
Check(new MediaStreamInfo(3, "subtitle", "subrip", "jpn", "Japanese").CanConvertToMovText,
    "text subtitle conversion support");
Check(!new MediaStreamInfo(4, "subtitle", "hdmv_pgs_subtitle", "jpn", null).CanConvertToMovText,
    "bitmap subtitle safe exclusion");

var recoveryRoot = Path.Combine(Environment.CurrentDirectory, "artifacts", "performance", "job-recovery-test");
var recoveryWorkspace = Path.Combine(recoveryRoot, Guid.NewGuid().ToString("N"));
var recoveryService = new JobRecoveryService(recoveryRoot);
var recoveryManifest = recoveryService.Create(recoveryWorkspace, Settings());
Check(recoveryService.FindRecoverable().All(item => item.WorkspacePath != recoveryWorkspace),
    "running job excluded from recovery");
recoveryService.Update(recoveryManifest, JobManifestStatus.Interrupted, "Interrupted", "Upscaled", "test");
Check(recoveryService.FindRecoverable().Any(item => item.WorkspacePath == recoveryWorkspace),
    "recoverable job discovery");
recoveryService.Update(recoveryManifest, JobManifestStatus.Completed, "Completed", "Completed");
Check(recoveryService.FindRecoverable().All(item => item.WorkspacePath != recoveryWorkspace),
    "completed job excluded from recovery");
var alternateRecovery = new JobRecoveryService(new[] { recoveryRoot, WorkspaceStorageService.LegacyDefaultRoot });
Check(alternateRecovery.IsValidWorkspace(recoveryWorkspace), "custom workspace recovery root");

var temporaryRoot = Path.Combine(Environment.CurrentDirectory, "artifacts", "performance", "workspace-storage-test");
var temporaryRootInfo = WorkspaceStorageService.PrepareRoot(temporaryRoot);
Check(Directory.Exists(temporaryRootInfo.Path) && temporaryRootInfo.AvailableFreeBytes > 0,
    "custom workspace root writable");

var updateService = new ToolUpdateService(new ToolLocator(), new UpdateStubHandler(offline: false));
var updateReport = await updateService.CheckAsync(CancellationToken.None);
Check(updateReport.Results.Count == 3 && updateReport.Results.All(x => x.State == ToolUpdateState.UpdateAvailable),
    "tool update available responses");
var offlineReport = await new ToolUpdateService(new ToolLocator(), new UpdateStubHandler(offline: true))
    .CheckAsync(CancellationToken.None);
Check(offlineReport.Results.All(x => x.State == ToolUpdateState.Error), "tool update offline fallback");

if (args.Contains("--scene-integration", StringComparer.OrdinalIgnoreCase))
{
    var input = Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, "artifacts", "test", "scene-cut.mp4"));
    var output = Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, "artifacts", "test", "scene-cut-restored.mp4"));
    var locator = new ToolLocator();
    var pipeline = new PipelineService(locator, new VideoProbeService(locator));
    var lines = new List<string>();
    await pipeline.ExecuteAsync(new VideoJobSettings
    {
        InputPath = input,
        OutputPath = output,
        OutputResolution = OutputResolutionMode.Original,
        FrameRateMode = FrameRateMode.Double,
        AspectRatioMode = AspectRatioMode.Fit,
        MonitorWidth = 1920,
        MonitorHeight = 1080,
        MonitorRefreshRate = 60,
        Denoise = false,
        ProtectSceneChanges = true,
        KeepWorkspace = true
    }, new Progress<PipelineProgress>(), line =>
    {
        lines.Add(line);
        Console.WriteLine(line);
    }, CancellationToken.None);
    Check(File.Exists(output) && new FileInfo(output).Length > 0, "scene-change end-to-end output");
    Check(lines.Any(line => line.Contains("1箇所を検出", StringComparison.Ordinal) &&
                           line.Contains("2枚を安全な隣接フレームへ置換", StringComparison.Ordinal)),
        "scene-change end-to-end protection");
}

if (args.Contains("--stream-integration", StringComparer.OrdinalIgnoreCase))
{
    var input = Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, "artifacts", "test", "stream-test.mkv"));
    var output = Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, "artifacts", "test", "stream-test-restored.mp4"));
    var locator = new ToolLocator();
    var probe = new VideoProbeService(locator);
    var inputInfo = await probe.ProbeContainerAsync(input, CancellationToken.None);
    Check(inputInfo.AudioStreams.Count == 2 && inputInfo.SubtitleStreams.Count == 1 && inputInfo.ChapterCount == 2,
        "input stream fixture");
    await new PipelineService(locator, probe).ExecuteAsync(new VideoJobSettings
    {
        InputPath = input,
        OutputPath = output,
        OutputResolution = OutputResolutionMode.Original,
        FrameRateMode = FrameRateMode.Keep,
        AspectRatioMode = AspectRatioMode.Fit,
        MonitorWidth = 1920,
        MonitorHeight = 1080,
        Denoise = false,
        KeepWorkspace = true
    }, new Progress<PipelineProgress>(), Console.WriteLine, CancellationToken.None);
    var outputInfo = await probe.ProbeContainerAsync(output, CancellationToken.None);
    var outputMetadata = await probe.ProbeAsync(output, CancellationToken.None);
    Check(outputInfo.AudioStreams.Count == 2 && outputInfo.SubtitleStreams.Count == 1 && outputInfo.ChapterCount == 2,
        "audio subtitle chapter preservation");
    Check(outputInfo.AudioStreams.Select(stream => stream.Language).SequenceEqual(new[] { "jpn", "eng" }) &&
          outputInfo.SubtitleStreams[0].Language == "jpn", "stream language metadata preservation");
    Check(outputMetadata.DurationSeconds >= 1.9, "subtitle does not truncate video");
}

if (args.Contains("--recovery-integration", StringComparer.OrdinalIgnoreCase))
{
    var input = Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, "artifacts", "test", "scene-cut.mp4"));
    var output = Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, "artifacts", "test", "recovery-restored.mp4"));
    var locator = new ToolLocator();
    var probe = new VideoProbeService(locator);
    var pipeline = new PipelineService(locator, probe);
    var settings = new VideoJobSettings
    {
        InputPath = input,
        OutputPath = output,
        OutputResolution = OutputResolutionMode.Original,
        FrameRateMode = FrameRateMode.Double,
        AspectRatioMode = AspectRatioMode.Fit,
        MonitorWidth = 1920,
        MonitorHeight = 1080,
        Denoise = false,
        KeepWorkspace = true
    };
    var cancellation = new CancellationTokenSource();
    string? workspace = null;
    try
    {
        await pipeline.ExecuteAsync(settings, new Progress<PipelineProgress>(), line =>
        {
            Console.WriteLine(line);
            if (line.StartsWith("作業フォルダ: ", StringComparison.Ordinal))
                workspace = line["作業フォルダ: ".Length..];
            if (line.StartsWith("工程完了 [AIアップスケール]", StringComparison.Ordinal))
                cancellation.Cancel();
        }, cancellation.Token);
        throw new Exception("FAILED: recovery test did not cancel");
    }
    catch (OperationCanceledException)
    {
        Check(workspace is not null, "interrupted workspace recorded");
    }

    var manifest = new JobRecoveryService().Load(workspace!)
        ?? throw new Exception("FAILED: interrupted manifest missing");
    Check(manifest.Status == JobManifestStatus.Interrupted && manifest.LastCompletedStage == "Upscaled",
        "interrupted stage manifest");
    manifest.Settings!.ResumeWorkspace = manifest.WorkspacePath;
    var resumeLines = new List<string>();
    await new PipelineService(locator, probe).ExecuteAsync(manifest.Settings,
        new Progress<PipelineProgress>(), line =>
        {
            resumeLines.Add(line);
            Console.WriteLine(line);
        }, CancellationToken.None);
    Check(resumeLines.Any(line => line.Contains("完了済みのフレーム展開を再利用", StringComparison.Ordinal)) &&
          resumeLines.Any(line => line.Contains("完了済みのAIアップスケールを再利用", StringComparison.Ordinal)),
        "completed stages reused on resume");
    Check(File.Exists(output) && new FileInfo(output).Length > 0, "resumed job output");
}
Console.WriteLine($"ALL PASSED: {passed}");

sealed class UpdateStubHandler(bool offline) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (offline) throw new HttpRequestException("offline test");
        var uri = request.RequestUri?.AbsoluteUri ?? string.Empty;
        var body = uri.Contains("ffmpeg.org", StringComparison.OrdinalIgnoreCase)
            ? "<a href=\"ffmpeg-9.0.tar.xz\">ffmpeg-9.0.tar.xz</a>"
            : uri.Contains("Real-ESRGAN", StringComparison.OrdinalIgnoreCase)
                ? "{\"tag_name\":\"v0.3.0\"}"
                : "{\"tag_name\":\"20240101\"}";
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(body)
        });
    }
}
