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

foreach (var modelPreset in Enum.GetValues<UpscaleModelPreset>())
foreach (var qualityPreset in Enum.GetValues<QualityPreset>())
{
    var modelSettings = new VideoJobSettings
    {
        InputPath = "input.mp4", OutputPath = "output.mp4",
        ModelPreset = modelPreset, QualityPreset = qualityPreset
    };
    var execution = RealEsrganModelSelector.Select(modelSettings, 2);
    Check(execution.ModelName == "realesr-animevideov3" && execution.Scale == 2,
        $"2x model/scale compatibility {modelPreset}/{qualityPreset}");
}

var animeHigh4x = RealEsrganModelSelector.Select(new VideoJobSettings
{
    InputPath = "input.mp4", OutputPath = "output.mp4",
    ModelPreset = UpscaleModelPreset.Anime, QualityPreset = QualityPreset.High
}, 4);
Check(animeHigh4x.ModelName == "realesrgan-x4plus-anime" && animeHigh4x.Scale == 4,
    "anime high native 4x model");
var general4x = RealEsrganModelSelector.Select(new VideoJobSettings
{
    InputPath = "input.mp4", OutputPath = "output.mp4",
    ModelPreset = UpscaleModelPreset.General, QualityPreset = QualityPreset.High
}, 4);
Check(general4x.ModelName == "realesrgan-x4plus" && general4x.Scale == 4,
    "general native 4x model");
Check(!RealEsrganModelSelector.LegacySelectionWasCompatible(new VideoJobSettings
{
    InputPath = "input.mp4", OutputPath = "output.mp4",
    ModelPreset = UpscaleModelPreset.Anime, QualityPreset = QualityPreset.High
}, 2), "legacy anime high 2x mismatch rejected");
Check(!RealEsrganModelSelector.LegacySelectionWasCompatible(new VideoJobSettings
{
    InputPath = "input.mp4", OutputPath = "output.mp4",
    ModelPreset = UpscaleModelPreset.General, QualityPreset = QualityPreset.High
}, 2), "legacy general 2x mismatch rejected");
Check(RealEsrganModelSelector.LegacySelectionWasCompatible(new VideoJobSettings
{
    InputPath = "input.mp4", OutputPath = "output.mp4",
    ModelPreset = UpscaleModelPreset.Anime, QualityPreset = QualityPreset.Standard
}, 2), "legacy anime standard 2x remains resumable");
var invalidScaleRejected = false;
try { RealEsrganModelSelector.Select(Settings(), 3); }
catch (ArgumentOutOfRangeException) { invalidScaleRejected = true; }
Check(invalidScaleRejected, "unsupported Real-ESRGAN scale rejected");
var protectedManifest = new JobManifest
{
    RealEsrganModelName = animeHigh4x.ModelName,
    RealEsrganScale = animeHigh4x.Scale,
    RealEsrganUseTta = animeHigh4x.UseTta
};
Check(animeHigh4x.Matches(protectedManifest) &&
      !RealEsrganModelSelector.Select(new VideoJobSettings
      {
          InputPath = "input.mp4", OutputPath = "output.mp4",
          ModelPreset = UpscaleModelPreset.Anime, QualityPreset = QualityPreset.High
      }, 2).Matches(protectedManifest), "resume engine fingerprint prevents mixed AI frames");

Check(VideoRangeService.TryParseTimecode("20:00", out var twentyMinutes) && twentyMinutes == 1200 &&
      VideoRangeService.TryParseTimecode("01:02:03.5", out var detailedTime) && detailedTime == 3723.5,
    "range timecode parsing");
var longVideo = new VideoMetadata
{
    Width = 1920, Height = 1080, FramesPerSecond = 30, DurationSeconds = 3600,
    EstimatedFrameCount = 108000, FieldOrder = "progressive"
};
var rangeSettings = Settings();
rangeSettings = new VideoJobSettings
{
    InputPath = rangeSettings.InputPath, OutputPath = rangeSettings.OutputPath,
    OutputResolution = rangeSettings.OutputResolution, FrameRateMode = rangeSettings.FrameRateMode,
    AspectRatioMode = rangeSettings.AspectRatioMode, MonitorWidth = 1920, MonitorHeight = 1080,
    RangeEnabled = true, RangeStartSeconds = 1200, RangeEndSeconds = 1800
};
var selectedRange = VideoRangeService.Resolve(rangeSettings, longVideo);
Check(selectedRange.StartSeconds == 1200 && selectedRange.DurationSeconds == 600 && selectedRange.IsPartial,
    "20-to-30-minute range selection");
var previewRange = VideoRangeService.Resolve(new VideoJobSettings
{
    InputPath = "input.mp4", OutputPath = "output.mp4", RangeEnabled = true,
    RangeStartSeconds = 1200, RangeEndSeconds = 1800, PreviewOnly = true, PreviewSeconds = 10
}, longVideo);
Check(previewRange.StartSeconds == 1200 && previewRange.DurationSeconds == 10,
    "preview starts at selected range");
var rangePlan = service.CreatePlan(longVideo, Display(1920, 1080), rangeSettings);
var rangeEstimate = new ProcessingEstimateService().Calculate(longVideo, rangePlan, rangeSettings);
var fullEstimate = new ProcessingEstimateService().Calculate(longVideo, rangePlan, Settings());
Check(Math.Abs(rangeEstimate.Seconds / fullEstimate.Seconds - 1d / 6d) < 0.001,
    "range estimate uses selected duration");
var subtitleRangePath = Path.Combine(Environment.CurrentDirectory, "artifacts", "performance", "range-subtitle-test.srt");
Directory.CreateDirectory(Path.GetDirectoryName(subtitleRangePath)!);
File.WriteAllText(subtitleRangePath,
    "1\n00:00:00,000 --> 00:00:00,700\nFirst\n\n2\n00:00:00,900 --> 00:00:01,600\nSecond\n\n3\n00:00:01,700 --> 00:00:02,000\nOutside\n");
var clampedCues = SubtitleRangeService.ClampSrtFile(subtitleRangePath, 1.0);
var clampedText = File.ReadAllText(subtitleRangePath);
Check(clampedCues == 2 && clampedText.Contains("00:00:00,900 --> 00:00:01,000") &&
      !clampedText.Contains("Outside", StringComparison.Ordinal),
    "range subtitle cues are clamped");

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

var frameResumeRoot = Path.Combine(Environment.CurrentDirectory, "artifacts", "performance",
    "frame-resume-test", Guid.NewGuid().ToString("N"));
var frameResumeInput = Directory.CreateDirectory(Path.Combine(frameResumeRoot, "input_frames")).FullName;
var frameResumeOutput = Directory.CreateDirectory(Path.Combine(frameResumeRoot, "upscaled_frames")).FullName;
var completePngMarker = new byte[]
{
    137, 80, 78, 71, 13, 10, 26, 10,
    0, 0, 0, 0, 73, 69, 78, 68, 174, 66, 96, 130
};
for (var index = 0; index < 4; index++)
    File.WriteAllBytes(Path.Combine(frameResumeInput, $"{index:D8}.png"), completePngMarker);
File.WriteAllBytes(Path.Combine(frameResumeOutput, "00000000.png"), completePngMarker);
File.WriteAllBytes(Path.Combine(frameResumeOutput, "00000001.png"), completePngMarker);
File.WriteAllBytes(Path.Combine(frameResumeOutput, "00000002.png"), completePngMarker[..8]);
string? pendingResumeDirectory;
using (var pendingBatch = FrameResumeService.PreparePendingBatch(frameResumeInput, frameResumeOutput))
{
    pendingResumeDirectory = pendingBatch.TemporaryDirectory;
    var pendingNames = Directory.EnumerateFiles(pendingBatch.InputDirectory, "*.png")
        .Select(Path.GetFileName).OrderBy(x => x).ToArray();
    Check(pendingBatch.CompletedFrameCount == 2 && pendingBatch.PendingFrameCount == 2,
        "partial upscale resume counts completed frames");
    Check(pendingNames.SequenceEqual(new[] { "00000002.png", "00000003.png" }),
        "partial upscale resume batches only pending frames");
    Check(!File.Exists(Path.Combine(frameResumeOutput, "00000002.png")),
        "partial upscale resume removes truncated output");
}
Check(pendingResumeDirectory is not null && !Directory.Exists(pendingResumeDirectory),
    "partial upscale resume cleans temporary batch");
Directory.Delete(frameResumeRoot, recursive: true);

var frameProgressGate = new FrameProgressGate(1400);
Check(!frameProgressGate.TryAdvance(1400) && frameProgressGate.TryAdvance(1401) &&
      !frameProgressGate.TryAdvance(1401) && frameProgressGate.TryAdvance(1403),
    "frame progress notifies only after completed frame count advances");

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
var recoveryManifest = recoveryService.Create(recoveryWorkspace, rangeSettings);
var loadedRecoveryRange = recoveryService.Load(recoveryWorkspace)?.Settings;
Check(loadedRecoveryRange?.RangeEnabled == true && loadedRecoveryRange.RangeStartSeconds == 1200 &&
      loadedRecoveryRange.RangeEndSeconds == 1800, "range settings persist in job manifest");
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

var deletionRoot = Path.Combine(Environment.CurrentDirectory, "artifacts", "performance",
    "interrupted-job-deletion-test", Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(deletionRoot);
var deletionInput = Path.Combine(deletionRoot, "source.mp4");
var deletionOutput = Path.Combine(deletionRoot, "output.mp4");
File.WriteAllBytes(deletionInput, [1, 2, 3]);
File.WriteAllBytes(deletionOutput, [4, 5, 6]);
var deletionWorkspace = Path.Combine(deletionRoot, "interrupted-job");
var deletionService = new JobRecoveryService(deletionRoot);
var deletionManifest = deletionService.Create(deletionWorkspace, new VideoJobSettings
{
    InputPath = deletionInput,
    OutputPath = deletionOutput
});
File.WriteAllText(Path.Combine(deletionWorkspace, "magic-restorer.log"), "diagnostic log");
Directory.CreateDirectory(Path.Combine(deletionWorkspace, "input_frames"));
File.WriteAllBytes(Path.Combine(deletionWorkspace, "input_frames", "00000001.png"), new byte[4096]);
deletionService.Update(deletionManifest, JobManifestStatus.Interrupted, "Interrupted", "FramesExtracted");
var deletedJob = deletionService.DeleteRecoverableJob(deletionWorkspace);
Check(!Directory.Exists(deletionWorkspace) && File.Exists(deletionInput) && File.Exists(deletionOutput),
    "interrupted job deletion preserves source and output videos");
Check(File.Exists(deletedJob.ArchivedManifestPath) && File.Exists(deletedJob.ArchivedLogPath),
    "interrupted job deletion archives manifest and log");
Check(deletedJob.ReleasedBytes >= 4096,
    "interrupted job deletion reports released storage");

var runningDeletionWorkspace = Path.Combine(deletionRoot, "running-job");
var runningDeletionManifest = deletionService.Create(runningDeletionWorkspace, Settings());
var runningDeleteRejected = false;
try { deletionService.DeleteRecoverableJob(runningDeletionWorkspace); }
catch (InvalidOperationException) { runningDeleteRejected = true; }
Check(runningDeleteRejected && Directory.Exists(runningDeletionWorkspace),
    "running job deletion is rejected");
deletionService.Update(runningDeletionManifest, JobManifestStatus.Failed, "Failed", "None", "test cleanup");
deletionService.DeleteRecoverableJob(runningDeletionWorkspace);

var temporaryRoot = Path.Combine(Environment.CurrentDirectory, "artifacts", "performance", "workspace-storage-test");
var temporaryRootInfo = WorkspaceStorageService.PrepareRoot(temporaryRoot);
Check(Directory.Exists(temporaryRootInfo.Path) && temporaryRootInfo.AvailableFreeBytes > 0,
    "custom workspace root writable");

var historyRoot = Path.Combine(Environment.CurrentDirectory, "artifacts", "performance", "history-test");
Directory.CreateDirectory(historyRoot);
var historyResult = new PipelineExecutionResult(
    "history-test-job", "input.mp4", Path.Combine(historyRoot, "output.mp4"),
    Path.Combine(historyRoot, "completed-job"), Path.Combine(historyRoot, "Logs", "history-test.log"),
    DateTimeOffset.Now.AddMinutes(-2), DateTimeOffset.Now, 1280, 720, 30, 1920, 1080, 60,
    1024, 0, 120, UpscaleModelPreset.Anime, QualityPreset.High, PerformancePreset.Balanced, 60,
    new[] { new StagePerformance("AI", 60, 120, 2, 42, 2048) });
var historyService = new JobHistoryService();
var historyPath = historyService.Save(historyRoot, historyResult);
var historyEntries = historyService.Load(new[] { historyRoot });
Check(File.Exists(historyPath) && historyEntries.Any(entry => entry.JobId == "history-test-job"),
    "completed job history round-trip");
var calibration = new ProcessingEstimateService().Calibrate(historyEntries, new VideoJobSettings
{
    InputPath = "input.mp4",
    OutputPath = "output.mp4",
    ModelPreset = UpscaleModelPreset.Anime,
    QualityPreset = QualityPreset.High,
    PerformancePreset = PerformancePreset.Balanced
});
Check(calibration.SampleCount >= 1 && calibration.Factor > 1, "historical time estimate calibration");

var cleanupWorkspace = Directory.CreateDirectory(Path.Combine(historyRoot, "completed-job")).FullName;
File.WriteAllBytes(Path.Combine(cleanupWorkspace, "frame.png"), new byte[4096]);
var cleanupRecovery = new JobRecoveryService(historyRoot);
var cleanupManifest = cleanupRecovery.Create(cleanupWorkspace, Settings());
cleanupRecovery.Update(cleanupManifest, JobManifestStatus.Completed, "Completed", "Completed");
var interruptedWorkspace = Directory.CreateDirectory(Path.Combine(historyRoot, "interrupted-job")).FullName;
File.WriteAllBytes(Path.Combine(interruptedWorkspace, "frame.png"), new byte[4096]);
var interruptedManifest = cleanupRecovery.Create(interruptedWorkspace, Settings());
cleanupRecovery.Update(interruptedManifest, JobManifestStatus.Interrupted, "Interrupted", "Upscaled");
var usageBeforeCleanup = await WorkspaceStorageService.MeasureUsageAsync(historyRoot, CancellationToken.None);
var releasedBytes = WorkspaceStorageService.CleanupCompletedJobs(historyRoot);
Check(usageBeforeCleanup.CompletedJobCount == 1 && releasedBytes >= 4096 &&
      !Directory.Exists(cleanupWorkspace) && Directory.Exists(interruptedWorkspace),
    "safe cleanup preserves interrupted jobs");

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
        WorkspaceRootPath = Path.GetFullPath(Path.Combine(Environment.CurrentDirectory,
            "artifacts", "test", "scene-integration-workspace")),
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

if (args.Contains("--range-integration", StringComparer.OrdinalIgnoreCase))
{
    var input = Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, "artifacts", "test", "stream-test.mkv"));
    var output = Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, "artifacts", "test", "range-restored.mp4"));
    var workspaceRoot = Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, "artifacts", "test", "range-workspace"));
    var locator = new ToolLocator();
    var probe = new VideoProbeService(locator);
    var lines = new List<string>();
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
        RangeEnabled = true,
        RangeStartSeconds = 0.5,
        RangeEndSeconds = 1.5,
        WorkspaceRootPath = workspaceRoot,
        KeepWorkspace = false
    }, new Progress<PipelineProgress>(), line =>
    {
        lines.Add(line);
        Console.WriteLine(line);
    }, CancellationToken.None);
    var outputInfo = await probe.ProbeContainerAsync(output, CancellationToken.None);
    var outputMetadata = await probe.ProbeAsync(output, CancellationToken.None);
    Check(outputInfo.AudioStreams.Count == 2 && outputInfo.SubtitleStreams.Count == 1,
        "range output preserves audio and text subtitle streams");
    Check(outputInfo.ChapterCount == 0, "range output excludes untrimmed chapters");
    Check(outputMetadata.DurationSeconds is >= 0.9 and <= 1.1,
        "range output duration is one second");
    Check(lines.Any(line => line.Contains("00:00:00.5", StringComparison.Ordinal) &&
                           line.Contains("00:00:01.5", StringComparison.Ordinal)) &&
          lines.Any(line => line.Contains("範囲字幕", StringComparison.Ordinal)),
        "range selection and subtitle clamping logged");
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
