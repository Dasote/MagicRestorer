using MagicRestorer.Models;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;

namespace MagicRestorer.Services;

public sealed class PipelineService
{
    private readonly ToolLocator _toolLocator;
    private readonly VideoProbeService _probeService;
    private readonly ProcessRunner _runner = new();
    private readonly EncoderDetector _encoderDetector = new();
    private readonly HardwareMetricsService _hardwareMetrics = new();
    private readonly StorageInfoService _storageInfo = new();
    private readonly OutputPlanningService _planningService = new();
    private readonly ProcessingEstimateService _estimateService = new();
    private readonly SceneChangeProtectionService _sceneChangeProtection = new();

    public PipelineService(ToolLocator toolLocator, VideoProbeService probeService)
    {
        _toolLocator = toolLocator;
        _probeService = probeService;
    }

    public async Task<string> ExecuteAsync(
        VideoJobSettings settings,
        IProgress<PipelineProgress> progress,
        Action<string> log,
        CancellationToken cancellationToken)
        => (await ExecuteDetailedAsync(settings, progress, log, cancellationToken)).OutputPath;

    public async Task<PipelineExecutionResult> ExecuteDetailedAsync(
        VideoJobSettings settings,
        IProgress<PipelineProgress> progress,
        Action<string> log,
        CancellationToken cancellationToken)
    {
        var startedAt = DateTimeOffset.Now;
        var stageResults = new List<StagePerformance>();
        ValidateSettings(settings);
        var tools = _toolLocator.ResolveAll();
        var metadata = await _probeService.ProbeAsync(settings.InputPath, cancellationToken);
        var display = new DisplayInfo
        {
            Id = "job-display",
            DeviceName = "job-display",
            DisplayName = L("SelectedMonitor"),
            PixelWidth = settings.MonitorWidth > 0 ? settings.MonitorWidth : 1920,
            PixelHeight = settings.MonitorHeight > 0 ? settings.MonitorHeight : 1080,
            RefreshRate = settings.MonitorRefreshRate > 0 ? settings.MonitorRefreshRate : 60,
            WorkAreaWidth = settings.MonitorWidth,
            WorkAreaHeight = settings.MonitorHeight
        };
        var plan = _planningService.CreatePlan(metadata, display, settings);
        var selectedRange = VideoRangeService.Resolve(settings, metadata);
        var baselineEstimate = _estimateService.Calculate(metadata, plan, settings);
        var targetWidth = plan.OutputWidth;
        var targetHeight = plan.OutputHeight;
        var aiScale = plan.AiScale;
        var realEsrganPlan = RealEsrganModelSelector.Select(settings, aiScale);
        var missing = tools.GetMissingFor(plan.NeedsInterpolation);
        if (missing.Count > 0) throw new FileNotFoundException(string.Join(Environment.NewLine, missing));
        var workspaceRoot = WorkspaceStorageService.PrepareRoot(settings.WorkspaceRootPath);
        var jobRecovery = new JobRecoveryService(new[]
        {
            workspaceRoot.Path,
            WorkspaceStorageService.LegacyDefaultRoot
        });
        var isResume = !string.IsNullOrWhiteSpace(settings.ResumeWorkspace);
        if (isResume && !jobRecovery.IsValidWorkspace(settings.ResumeWorkspace!))
            throw new InvalidOperationException(L("InvalidResumeWorkspace"));
        var workspace = isResume ? Path.GetFullPath(settings.ResumeWorkspace!) : CreateWorkspace(workspaceRoot.Path);
        var inputFrames = Directory.CreateDirectory(Path.Combine(workspace, "input_frames")).FullName;
        var upscaledFrames = Directory.CreateDirectory(Path.Combine(workspace, "upscaled_frames")).FullName;
        var rifeInputFrames = Directory.CreateDirectory(Path.Combine(workspace, "rife_input_frames")).FullName;
        var interpolatedFrames = Directory.CreateDirectory(Path.Combine(workspace, "interpolated_frames")).FullName;
        var logPath = Path.Combine(workspace, "magic-restorer.log");
        var manifest = jobRecovery.Load(workspace) ?? jobRecovery.Create(workspace, settings);
        if (manifest.Settings is null) manifest.Settings = settings;
        var lastCompletedStage = manifest.LastCompletedStage;

        if (isResume && HasAiStageArtifacts(workspace, lastCompletedStage) &&
            !CanReuseAiStage(manifest, settings, realEsrganPlan))
        {
            throw new InvalidOperationException(L("UnsafeLegacyResume"));
        }

        manifest.SchemaVersion = 2;
        manifest.RealEsrganModelName = realEsrganPlan.ModelName;
        manifest.RealEsrganScale = realEsrganPlan.Scale;
        manifest.RealEsrganUseTta = realEsrganPlan.UseTta;
        jobRecovery.Update(manifest, JobManifestStatus.Running, "Preparing", lastCompletedStage);

        using var logWriter = new StreamWriter(logPath, append: true, new UTF8Encoding(false))
        {
            AutoFlush = true
        };
        var logLock = new object();

        void WriteLog(string message)
        {
            var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}";
            log(message);
            lock (logLock) logWriter.WriteLine(line);
        }

        WriteLog(L("WorkspaceLog", workspace));
        WriteLog(L("TempRootLog", workspaceRoot.Path, workspaceRoot.AvailableFreeBytes / 1_073_741_824d));
        var sourceFramesForEstimate = Math.Max(1,
            (long)Math.Round(selectedRange.DurationSeconds * metadata.FramesPerSecond));
        var aiPixelsForEstimate = (double)metadata.Width * aiScale * metadata.Height * aiScale;
        var rawWorkspaceEstimate = sourceFramesForEstimate *
            ((double)metadata.Width * metadata.Height * 3 + aiPixelsForEstimate * 3);
        if (plan.NeedsInterpolation) rawWorkspaceEstimate += sourceFramesForEstimate * plan.FrameRatio * aiPixelsForEstimate * 3;
        WriteLog(L("RawEstimateLog", rawWorkspaceEstimate / 1_073_741_824d));
        if (workspaceRoot.AvailableFreeBytes < rawWorkspaceEstimate)
            WriteLog(L("LowSpaceWarning"));
        if (isResume) WriteLog(L("ResumeStageLog", lastCompletedStage));
        WriteLog(L("InputMetadataLog", metadata.ToDisplayString()));
        WriteLog(selectedRange.IsPartial
            ? L("SelectedRangeLog", VideoRangeService.FormatTimecode(selectedRange.StartSeconds),
                VideoRangeService.FormatTimecode(selectedRange.EndSeconds), selectedRange.DurationSeconds)
            : L("FullRangeLog", selectedRange.DurationSeconds));
        WriteLog(L("OutputResolutionLog", targetWidth, targetHeight, aiScale));
        WriteLog(L("OutputFpsLog", plan.OutputFramesPerSecond, plan.PixelRatio, plan.FrameRatio));
        WriteLog(L("AspectLog", settings.AspectRatioMode, plan.VideoFilter));
        if (!string.IsNullOrWhiteSpace(plan.Warning)) WriteLog(L("WarningLog", plan.Warning.Replace(Environment.NewLine, " ")));
        WriteLog(L("IntermediateFormatLog"));
        WriteLog(L("RealSettingsLog", settings.RealEsrganGpuId, settings.RealEsrganTileSize == 0 ? "auto" : settings.RealEsrganTileSize, settings.RealEsrganLoadThreads, settings.RealEsrganProcessThreads, settings.RealEsrganSaveThreads));
        WriteLog(L("RealModelPlanLog", realEsrganPlan.ModelName, realEsrganPlan.Scale,
            realEsrganPlan.UseTta ? "on" : "off"));
        WriteLog(L("PresetsLog", settings.QualityPreset, settings.PerformancePreset));
        LogWorkspaceDrive(workspace, WriteLog);
        var storage = await _storageInfo.TryDetectAsync(workspace, cancellationToken);
        if (storage is not null)
        {
            WriteLog(L("StorageDetectedLog", storage.Drive, storage.DeviceName, storage.MediaType, storage.BusType));
            if (!storage.IsSsd)
                WriteLog(L("HddWarning"));
        }
        else
        {
            WriteLog(L("StorageUnknown"));
        }

        try
        {
            var extractionFps = plan.OutputFramesPerSecond < metadata.FramesPerSecond - 0.01
                ? plan.OutputFramesPerSecond : (double?)null;
            IReadOnlyList<double> sceneChangeTimes;
            long inputCount;
            if (isResume && StageRank(lastCompletedStage) >= StageRank("FramesExtracted") && CountPng(inputFrames) >= 2)
            {
                inputCount = CountPng(inputFrames);
                sceneChangeTimes = manifest.SceneChangeTimes;
                WriteLog(L("ResumeExtract", inputCount));
            }
            else
            {
                jobRecovery.Update(manifest, JobManifestStatus.Running, "Extracting", lastCompletedStage);
                progress.Report(new PipelineProgress(L("StageExtract"), 2, L("ExtractMessage")));
                var extractTimer = Stopwatch.StartNew();
                sceneChangeTimes = await ExtractFramesAsync(settings, selectedRange, tools.Ffmpeg!, inputFrames,
                    extractionFps, settings.ProtectSceneChanges && plan.NeedsInterpolation, WriteLog, cancellationToken);
                extractTimer.Stop();
                inputCount = CountPng(inputFrames);
                if (inputCount < 2) throw new InvalidOperationException(L("FramesMissing"));
                WriteLog(L("StageCompletedFrames", L("StageExtract"), extractTimer.Elapsed, inputCount,
                    inputCount / Math.Max(0.001, extractTimer.Elapsed.TotalSeconds), extractTimer.Elapsed.TotalMilliseconds / inputCount));
                stageResults.Add(new StagePerformance(L("StageExtract"), extractTimer.Elapsed.TotalSeconds,
                    inputCount, inputCount / Math.Max(0.001, extractTimer.Elapsed.TotalSeconds), null, null));
                lastCompletedStage = "FramesExtracted";
                jobRecovery.Update(manifest, JobManifestStatus.Running, "Upscaling", lastCompletedStage,
                    sceneChangeTimes: sceneChangeTimes);
            }
            if (inputCount < 2) throw new InvalidOperationException(L("FramesMissing"));

            var completedUpscaledFrames = isResume
                ? FrameResumeService.CountCompleteFrames(inputFrames, upscaledFrames)
                : 0;
            if (isResume && completedUpscaledFrames >= inputCount)
            {
                WriteLog(L("ResumeUpscale", completedUpscaledFrames));
                lastCompletedStage = "Upscaled";
                jobRecovery.Update(manifest, JobManifestStatus.Running,
                    plan.NeedsInterpolation ? "Interpolating" : "Encoding", lastCompletedStage);
            }
            else
            {
                jobRecovery.Update(manifest, JobManifestStatus.Running, "Upscaling", lastCompletedStage);
                progress.Report(new PipelineProgress(L("StageUpscale"), 18, L("UpscaleMessage")));
                stageResults.Add(await RunRealEsrganAsync(settings, realEsrganPlan, tools.RealEsrgan!, inputFrames,
                    upscaledFrames, inputCount, progress, WriteLog, cancellationToken));
                lastCompletedStage = "Upscaled";
                jobRecovery.Update(manifest, JobManifestStatus.Running,
                    plan.NeedsInterpolation ? "Interpolating" : "Encoding", lastCompletedStage);
            }

            var encodeFrames = upscaledFrames;
            var encodeVideoFilter = plan.VideoFilter;
            var outputFps = plan.OutputFramesPerSecond;
            var preScaleBeforeInterpolation = plan.NeedsInterpolation &&
                ShouldPreScaleBeforeInterpolation(settings, metadata, plan);
            if (preScaleBeforeInterpolation) encodeVideoFilter = "null";

            if (plan.NeedsInterpolation)
            {
                var targetFrames = Math.Max(2, (long)Math.Round(inputCount * plan.FrameRatio));
                if (isResume && StageRank(lastCompletedStage) >= StageRank("Interpolated") && CountPng(interpolatedFrames) >= 2)
                {
                    WriteLog(L("ResumeInterpolation", CountPng(interpolatedFrames)));
                }
                else
                {
                    var interpolationInput = upscaledFrames;
                    if (preScaleBeforeInterpolation)
                    {
                        if (CountPng(rifeInputFrames) < inputCount)
                        {
                            progress.Report(new PipelineProgress(L("StagePreResize"), 66,
                                L("PreResizeMessage", targetWidth, targetHeight)));
                            await ResizeFramesAsync(tools.Ffmpeg!, upscaledFrames, rifeInputFrames,
                                plan.VideoFilter, inputCount, WriteLog, cancellationToken);
                        }
                        interpolationInput = rifeInputFrames;
                        WriteLog(L("PreResizeOptimization", targetWidth, targetHeight));
                    }

                    jobRecovery.Update(manifest, JobManifestStatus.Running, "Interpolating", lastCompletedStage);
                    progress.Report(new PipelineProgress(L("StageInterpolation"), 68, L("InterpolationMessage", targetFrames)));
                    stageResults.Add(await RunRifeAsync(settings, tools.Rife!, interpolationInput,
                        interpolatedFrames, targetFrames, progress, WriteLog, cancellationToken));
                    if (settings.ProtectSceneChanges && sceneChangeTimes.Count > 0)
                    {
                        var analyzedDuration = selectedRange.DurationSeconds;
                        var protectedFrames = _sceneChangeProtection.Apply(interpolationInput, interpolatedFrames,
                            sceneChangeTimes, analyzedDuration);
                        WriteLog(L("SceneProtectionLog", sceneChangeTimes.Count, protectedFrames));
                    }
                    lastCompletedStage = "Interpolated";
                    jobRecovery.Update(manifest, JobManifestStatus.Running, "Encoding", lastCompletedStage);
                }
                encodeFrames = interpolatedFrames;
            }

            jobRecovery.Update(manifest, JobManifestStatus.Running, "Encoding", lastCompletedStage);
            progress.Report(new PipelineProgress(L("StageEncoding"), 88, L("EncodingMessage")));
            var encodeTimer = Stopwatch.StartNew();
            await EncodeOutputAsync(settings, selectedRange, tools.Ffmpeg!, encodeFrames, outputFps, encodeVideoFilter,
                progress, WriteLog, cancellationToken);
            encodeTimer.Stop();
            WriteLog(L("EncodingComplete", encodeTimer.Elapsed));
            var encodedFrames = CountPng(encodeFrames);
            stageResults.Add(new StagePerformance(L("StageEncoding"), encodeTimer.Elapsed.TotalSeconds,
                encodedFrames, encodedFrames / Math.Max(0.001, encodeTimer.Elapsed.TotalSeconds), null, null));

            if (!File.Exists(settings.OutputPath) || new FileInfo(settings.OutputPath).Length == 0)
                throw new InvalidOperationException(L("OutputMissing"));

            progress.Report(new PipelineProgress(L("StageComplete"), 100, L("ProcessingComplete")));
            WriteLog(L("OutputLog", settings.OutputPath));
            jobRecovery.Update(manifest, JobManifestStatus.Completed, "Completed", "Completed");

            var logArchivePath = BuildLogArchivePath(workspaceRoot.Path, workspace);
            WriteLog(L("LogArchivePath", logArchivePath));
            var logArchived = TryArchiveLog(logPath, logArchivePath, logWriter, message => log(message));
            var completedAt = DateTimeOffset.Now;
            var executionResult = new PipelineExecutionResult(
                manifest.JobId,
                settings.InputPath,
                settings.OutputPath,
                workspace,
                logArchived ? logArchivePath : logPath,
                startedAt,
                completedAt,
                metadata.Width,
                metadata.Height,
                metadata.FramesPerSecond,
                targetWidth,
                targetHeight,
                plan.OutputFramesPerSecond,
                new FileInfo(settings.OutputPath).Length,
                selectedRange.StartSeconds,
                selectedRange.DurationSeconds,
                settings.ModelPreset,
                settings.QualityPreset,
                settings.PerformancePreset,
                baselineEstimate.Seconds,
                stageResults);
            try
            {
                var historyPath = new JobHistoryService().Save(workspaceRoot.Path, executionResult);
                WriteLog(L("HistorySaved", historyPath));
            }
            catch (Exception ex)
            {
                WriteLog(L("HistorySaveFailed", ex.Message));
            }

            if (!settings.KeepWorkspace && logArchived)
            {
                WriteLog(L("DeleteWorkspace"));
                logWriter.Flush();
                logWriter.Close();
                TryDeleteDirectory(workspace, message => log(message));
            }
            else if (!settings.KeepWorkspace)
            {
                WriteLog(L("ArchiveFailedKeep"));
            }

            return executionResult;
        }
        catch (OperationCanceledException)
        {
            jobRecovery.Update(manifest, JobManifestStatus.Interrupted, "Interrupted", lastCompletedStage,
                L("InterruptedReason"));
            WriteLog(L("InterruptedLog"));
            WriteLog(L("KeepDiagnostic"));
            throw;
        }
        catch (Exception ex)
        {
            jobRecovery.Update(manifest, JobManifestStatus.Failed, "Failed", lastCompletedStage, ex.Message);
            WriteLog(L("ProcessingFailedLog", ex));
            WriteLog(L("KeepDiagnostic"));
            throw;
        }
    }

    private async Task<IReadOnlyList<double>> ExtractFramesAsync(
        VideoJobSettings settings,
        VideoRange range,
        string ffmpeg,
        string outputDirectory,
        double? extractionFps,
        bool detectSceneChanges,
        Action<string> log,
        CancellationToken cancellationToken)
    {
        var args = new List<string> { "-hide_banner", "-y" };
        if (range.IsPartial)
        {
            args.AddRange(new[]
            {
                "-ss", range.StartSeconds.ToString("0.########", CultureInfo.InvariantCulture),
                "-t", range.DurationSeconds.ToString("0.########", CultureInfo.InvariantCulture)
            });
        }

        args.AddRange(new[] { "-i", settings.InputPath, "-map", "0:v:0" });

        var filters = new List<string>();
        if (settings.Deinterlace) filters.Add("bwdif=mode=send_frame:parity=auto:deint=all");
        if (settings.Denoise) filters.Add("hqdn3d=1.5:1.5:6:6");
        if (extractionFps is not null) filters.Add($"fps={extractionFps.Value.ToString("0.########", CultureInfo.InvariantCulture)}");
        if (detectSceneChanges) filters.Add("scdet=t=12");
        if (filters.Count > 0) args.AddRange(new[] { "-vf", string.Join(',', filters) });

        args.AddRange(new[]
        {
            "-fps_mode", "passthrough",
            "-compression_level", "1",
            "-start_number", "0",
            Path.Combine(outputDirectory, "%08d.png")
        });

        var result = await _runner.RunAsync(new ProcessCommand(ffmpeg, args), log, cancellationToken);
        EnsureSuccess(result, L("FfmpegExtractStage"));
        var sceneChangeTimes = detectSceneChanges
            ? _sceneChangeProtection.ParseSceneChangeTimes(result.StandardError)
            : Array.Empty<double>();
        if (detectSceneChanges)
            log(L("SceneDetected", sceneChangeTimes.Count));
        return sceneChangeTimes;
    }

    private async Task<StagePerformance> RunRealEsrganAsync(
        VideoJobSettings settings,
        RealEsrganExecutionPlan executionPlan,
        string executable,
        string inputDirectory,
        string outputDirectory,
        long expectedFrames,
        IProgress<PipelineProgress> progress,
        Action<string> log,
        CancellationToken cancellationToken)
    {
        var exeDirectory = Path.GetDirectoryName(executable)!;
        var modelPath = Path.Combine(exeDirectory, "models");
        ValidateRealEsrganModelFiles(modelPath, executionPlan);

        using var frameBatch = FrameResumeService.PreparePendingBatch(inputDirectory, outputDirectory);
        if (frameBatch.CompletedFrameCount > 0)
            log(L("ResumePartialUpscale", frameBatch.CompletedFrameCount, frameBatch.PendingFrameCount));
        if (frameBatch.CopiedFrameCount > 0)
            log(L("ResumeCopyFallback", frameBatch.CopiedFrameCount));

        var args = new List<string>
        {
            "-i", frameBatch.InputDirectory,
            "-o", outputDirectory,
            "-s", executionPlan.Scale.ToString(CultureInfo.InvariantCulture),
            "-m", modelPath,
            "-n", executionPlan.ModelName,
            "-f", "png",
            "-g", settings.RealEsrganGpuId.ToString(CultureInfo.InvariantCulture),
            "-t", settings.RealEsrganTileSize.ToString(CultureInfo.InvariantCulture),
            "-j", $"{settings.RealEsrganLoadThreads}:{settings.RealEsrganProcessThreads}:{settings.RealEsrganSaveThreads}"
        };
        if (executionPlan.UseTta)
        {
            args.Add("-x");
            log(L("HighestTtaLog"));
        }

        log(L("RealCommand", FormatCommand(executable, args)));
        var runTask = _runner.RunAsync(new ProcessCommand(executable, args, exeDirectory),
            line => { if (!IsNoisyToolProgress(line)) log(line); }, cancellationToken);
        var stats = await MonitorFramesAsync(runTask, outputDirectory, expectedFrames,
            frameBatch.CompletedFrameCount, 18, 65,
            L("StageUpscale"), progress, log, settings.RealEsrganGpuId, cancellationToken);
        var result = await runTask;
        EnsureSuccess(result, "Real-ESRGAN");

        var outputCount = FrameResumeService.CountCompleteFrames(inputDirectory, outputDirectory);
        if (outputCount < expectedFrames)
            throw new InvalidOperationException(L("UpscaledFramesMissing", outputCount, expectedFrames));
        LogStageStats(L("StageUpscale"), stats, frameBatch.PendingFrameCount, result, log);
        return CreateStagePerformance(L("StageUpscale"), stats, frameBatch.PendingFrameCount);
    }

    private async Task<StagePerformance> RunRifeAsync(
        VideoJobSettings settings,
        string executable,
        string inputDirectory,
        string outputDirectory,
        long expectedFrames,
        IProgress<PipelineProgress> progress,
        Action<string> log,
        CancellationToken cancellationToken)
    {
        var exeDirectory = Path.GetDirectoryName(executable)!;
        var modelPath = FindRifeModelDirectory(exeDirectory);
        var rifeThreads = settings.PerformancePreset switch
        {
            PerformancePreset.Fast => "2:2:4",
            PerformancePreset.Maximum => "2:4:4",
            _ => "1:2:2"
        };
        var args = new List<string>
        {
            "-i", inputDirectory,
            "-o", outputDirectory,
            "-m", modelPath,
            "-f", "%08d.png",
            "-n", expectedFrames.ToString(CultureInfo.InvariantCulture),
            "-g", settings.RealEsrganGpuId.ToString(CultureInfo.InvariantCulture),
            "-j", rifeThreads
        };

        log(L("RifeCommand", FormatCommand(executable, args)));
        var runTask = _runner.RunAsync(new ProcessCommand(executable, args, exeDirectory),
            line => { if (!IsNoisyToolProgress(line)) log(line); }, cancellationToken);
        var stats = await MonitorFramesAsync(runTask, outputDirectory, expectedFrames, 0, 68, 86,
            L("StageInterpolation"), progress, log, settings.RealEsrganGpuId, cancellationToken);
        var result = await runTask;
        EnsureSuccess(result, "RIFE");

        var outputCount = CountPng(outputDirectory);
        if (outputCount < 2)
            throw new InvalidOperationException(L("RifeOutputMissing"));
        LogStageStats(L("StageInterpolation"), stats, outputCount, result, log);
        return CreateStagePerformance(L("StageInterpolation"), stats, outputCount);
    }

    private async Task ResizeFramesAsync(
        string ffmpeg,
        string inputDirectory,
        string outputDirectory,
        string videoFilter,
        long expectedFrames,
        Action<string> log,
        CancellationToken cancellationToken)
    {
        var timer = Stopwatch.StartNew();
        var args = new List<string>
        {
            "-hide_banner", "-y",
            "-framerate", "1",
            "-start_number", "0",
            "-i", Path.Combine(inputDirectory, "%08d.png"),
            "-vf", videoFilter,
            "-fps_mode", "passthrough",
            "-compression_level", "1",
            "-start_number", "0",
            Path.Combine(outputDirectory, "%08d.png")
        };
        log(L("ResizeCommand", FormatCommand(ffmpeg, args)));
        var result = await _runner.RunAsync(new ProcessCommand(ffmpeg, args),
            line => { if (!IsNoisyToolProgress(line)) log(line); }, cancellationToken);
        EnsureSuccess(result, L("FfmpegResizeStage"));
        timer.Stop();
        var count = CountPng(outputDirectory);
        if (count < expectedFrames)
            throw new InvalidOperationException(L("ResizeFramesMissing", count, expectedFrames));
        log(L("ResizeComplete", timer.Elapsed, count, count / Math.Max(0.001, timer.Elapsed.TotalSeconds)));
    }

    private async Task EncodeOutputAsync(
        VideoJobSettings settings,
        VideoRange range,
        string ffmpeg,
        string frameDirectory,
        double outputFps,
        string videoFilter,
        IProgress<PipelineProgress> progress,
        Action<string> log,
        CancellationToken cancellationToken)
    {
        var outputDirectory = Path.GetDirectoryName(Path.GetFullPath(settings.OutputPath));
        if (string.IsNullOrWhiteSpace(outputDirectory))
            throw new InvalidOperationException(L("OutputFolderUnknown"));
        Directory.CreateDirectory(outputDirectory);
        var encoder = await _encoderDetector.DetectAsync(ffmpeg, cancellationToken);
        log(L("EncoderSelected", encoder));
        var outputDuration = CountPng(frameDirectory) / Math.Max(0.001, outputFps);
        var containerInfo = await _probeService.ProbeContainerAsync(settings.InputPath, cancellationToken);
        var textSubtitles = containerInfo.SubtitleStreams.Where(stream => stream.CanConvertToMovText).ToArray();
        var skippedSubtitles = containerInfo.SubtitleStreams.Where(stream => !stream.CanConvertToMovText).ToArray();
        var rangeSubtitles = range.IsPartial
            ? await PrepareRangeSubtitlesAsync(ffmpeg, settings.InputPath, frameDirectory, range,
                Math.Min(range.DurationSeconds, outputDuration), textSubtitles, log, cancellationToken)
            : Array.Empty<RangeSubtitleInput>();
        var preservedSubtitleCount = range.IsPartial ? rangeSubtitles.Length : textSubtitles.Length;
        log(L("StreamsPreserved", containerInfo.AudioStreams.Count, preservedSubtitleCount,
            range.IsPartial ? 0 : containerInfo.ChapterCount));
        if (skippedSubtitles.Length > 0)
            log(L("ExcludeSubtitles", string.Join(", ", skippedSubtitles.Select(stream => $"#{stream.Index} {stream.CodecName}"))));

        var args = new List<string>
        {
            "-hide_banner", "-y",
            "-framerate", outputFps.ToString("0.########", CultureInfo.InvariantCulture),
            "-start_number", "0",
            "-i", Path.Combine(frameDirectory, "%08d.png")
        };
        if (range.IsPartial)
        {
            args.AddRange(new[]
            {
                "-ss", range.StartSeconds.ToString("0.########", CultureInfo.InvariantCulture),
                "-t", range.DurationSeconds.ToString("0.########", CultureInfo.InvariantCulture)
            });
        }
        args.AddRange(new[]
        {
            "-i", settings.InputPath
        });
        foreach (var subtitle in rangeSubtitles)
            args.AddRange(new[] { "-i", subtitle.Path });
        args.AddRange(new[] { "-map", "0:v:0", "-map", "1:a?" });
        if (range.IsPartial)
        {
            for (var index = 0; index < rangeSubtitles.Length; index++)
                args.AddRange(new[] { "-map", $"{index + 2}:0" });
        }
        else
        {
            foreach (var subtitle in textSubtitles)
                args.AddRange(new[] { "-map", $"1:{subtitle.Index}" });
        }
        args.AddRange(new[]
        {
            "-map_metadata", "1",
            "-map_chapters", range.IsPartial ? "-1" : "1",
            "-vf", videoFilter
        });
        if (range.IsPartial && containerInfo.ChapterCount > 0)
            log(L("RangeChaptersExcluded", containerInfo.ChapterCount));
        for (var index = 0; index < rangeSubtitles.Length; index++)
        {
            var stream = rangeSubtitles[index].Stream;
            if (!string.IsNullOrWhiteSpace(stream.Language))
                args.AddRange(new[] { $"-metadata:s:s:{index}", $"language={stream.Language}" });
            if (!string.IsNullOrWhiteSpace(stream.Title))
                args.AddRange(new[] { $"-metadata:s:s:{index}", $"title={stream.Title}" });
        }

        if (encoder == VideoEncoderKind.HevcNvenc)
        {
            var nvencPreset = settings.QualityPreset == QualityPreset.Standard ? "p5" : "p7";
            var cq = settings.QualityPreset switch
            {
                QualityPreset.Standard => "20",
                QualityPreset.Highest => "16",
                _ => "18"
            };
            args.AddRange(new[]
            {
                "-c:v", "hevc_nvenc",
                "-preset", nvencPreset,
                "-rc", "vbr",
                "-cq", cq,
                "-b:v", "0"
            });
        }
        else
        {
            var x264Preset = settings.QualityPreset switch
            {
                QualityPreset.Standard => "medium",
                QualityPreset.Highest => "veryslow",
                _ => "slow"
            };
            var crf = settings.QualityPreset switch
            {
                QualityPreset.Standard => "20",
                QualityPreset.Highest => "16",
                _ => "18"
            };
            args.AddRange(new[]
            {
                "-c:v", "libx264",
                "-preset", x264Preset,
                "-crf", crf
            });
        }

        args.AddRange(new[]
        {
            "-pix_fmt", "yuv420p",
            "-c:a", "aac",
            "-b:a", "192k",
        });
        if (preservedSubtitleCount > 0)
            args.AddRange(new[] { "-c:s", "mov_text" });
        args.AddRange(new[]
        {
            "-t", outputDuration.ToString("0.########", CultureInfo.InvariantCulture),
            "-movflags", "+faststart",
            settings.OutputPath
        });

        var result = await _runner.RunAsync(new ProcessCommand(ffmpeg, args), line =>
        {
            log(line);
            if (line.Contains("frame=", StringComparison.OrdinalIgnoreCase))
                progress.Report(new PipelineProgress(L("StageEncoding"), 94));
        }, cancellationToken);
        EnsureSuccess(result, L("FfmpegEncodeStage"));
    }

    private async Task<RangeSubtitleInput[]> PrepareRangeSubtitlesAsync(
        string ffmpeg,
        string inputPath,
        string frameDirectory,
        VideoRange range,
        double outputDuration,
        IReadOnlyList<MediaStreamInfo> streams,
        Action<string> log,
        CancellationToken cancellationToken)
    {
        if (streams.Count == 0) return Array.Empty<RangeSubtitleInput>();
        var workspace = Directory.GetParent(frameDirectory)?.FullName
            ?? throw new InvalidOperationException(L("OutputFolderUnknown"));
        var directory = Directory.CreateDirectory(Path.Combine(workspace, "range_subtitles")).FullName;
        var prepared = new List<RangeSubtitleInput>();
        foreach (var stream in streams)
        {
            var path = Path.Combine(directory, $"subtitle_{stream.Index:000}.srt");
            var args = new[]
            {
                "-hide_banner", "-y",
                "-ss", range.StartSeconds.ToString("0.########", CultureInfo.InvariantCulture),
                "-t", range.DurationSeconds.ToString("0.########", CultureInfo.InvariantCulture),
                "-i", inputPath,
                "-map", $"0:{stream.Index}",
                "-c:s", "srt",
                path
            };
            var result = await _runner.RunAsync(new ProcessCommand(ffmpeg, args),
                line => { if (!IsNoisyToolProgress(line)) log(line); }, cancellationToken);
            EnsureSuccess(result, L("RangeSubtitleStage"));
            var cueCount = SubtitleRangeService.ClampSrtFile(path, outputDuration);
            if (cueCount > 0)
            {
                prepared.Add(new RangeSubtitleInput(path, stream));
                log(L("RangeSubtitlePrepared", stream.Index, cueCount));
            }
            else
            {
                try { File.Delete(path); } catch { }
            }
        }
        return prepared.ToArray();
    }

    private sealed record RangeSubtitleInput(string Path, MediaStreamInfo Stream);

    private async Task<StageStats> MonitorFramesAsync(
        Task<ProcessResult> processTask,
        string outputDirectory,
        long expectedFrames,
        long initialFrames,
        double startPercent,
        double endPercent,
        string stage,
        IProgress<PipelineProgress> progress,
        Action<string> log,
        int gpuId,
        CancellationToken cancellationToken)
    {
        var timer = Stopwatch.StartNew();
        var gpuSamples = new List<HardwareMetrics>();
        var nextMetricsAt = TimeSpan.FromSeconds(5);
        var nextLogAt = TimeSpan.FromSeconds(30);
        DateTimeOffset? lowGpuSince = null;
        var idleWarningSent = false;
        var progressGate = new FrameProgressGate(initialFrames);

        void ReportCompletedFrames(long count)
        {
            if (!progressGate.TryAdvance(count)) return;
            var processedCount = Math.Max(0, count - initialFrames);
            var ratio = expectedFrames > 0 ? Math.Clamp((double)count / expectedFrames, 0, 1) : 0;
            var percent = startPercent + (endPercent - startPercent) * ratio;
            var rate = processedCount / Math.Max(0.001, timer.Elapsed.TotalSeconds);
            var remaining = rate > 0 && expectedFrames > count
                ? TimeSpan.FromSeconds((expectedFrames - count) / rate)
                : (TimeSpan?)null;
            progress.Report(new PipelineProgress(stage, percent,
                L("FrameProgress", stage, count, expectedFrames), remaining));
        }

        while (!processTask.IsCompleted)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var count = CountPng(outputDirectory);
            var processedCount = Math.Max(0, count - initialFrames);
            var rate = processedCount / Math.Max(0.001, timer.Elapsed.TotalSeconds);
            ReportCompletedFrames(count);

            if (timer.Elapsed >= nextMetricsAt)
            {
                // nvidia-smi is a separate process; sampling every 30 seconds keeps
                // diagnostics useful without measurably competing with inference.
                nextMetricsAt = timer.Elapsed + TimeSpan.FromSeconds(30);
                var metrics = await _hardwareMetrics.TryReadNvidiaAsync(gpuId, cancellationToken);
                if (metrics is not null)
                {
                    gpuSamples.Add(metrics);
                    if (metrics.GpuUtilizationPercent < 10)
                        lowGpuSince ??= DateTimeOffset.Now;
                    else
                        lowGpuSince = null;

                    if (!idleWarningSent && lowGpuSince is not null && DateTimeOffset.Now - lowGpuSince >= TimeSpan.FromMinutes(1))
                    {
                        idleWarningSent = true;
                        log(L("GpuIdleWarning"));
                    }

                    if (timer.Elapsed >= nextLogAt)
                    {
                        nextLogAt = timer.Elapsed + TimeSpan.FromSeconds(30);
                        var fps = processedCount / Math.Max(0.001, timer.Elapsed.TotalSeconds);
                        log(L("StageMeasurement", stage, count, expectedFrames, fps, metrics.GpuUtilizationPercent,
                            metrics.GpuMemoryUsedMiB, metrics.GpuMemoryTotalMiB, metrics.GpuPowerWatts));
                    }
                }
            }
            await Task.Delay(1000, cancellationToken);
        }

        // Capture a frame completed between the last timer tick and process exit.
        ReportCompletedFrames(CountPng(outputDirectory));
        timer.Stop();
        return new StageStats(timer.Elapsed, gpuSamples);
    }

    private sealed record StageStats(TimeSpan Elapsed, IReadOnlyList<HardwareMetrics> GpuSamples);

    private static StagePerformance CreateStagePerformance(string stage, StageStats stats, long frames)
        => new(stage, stats.Elapsed.TotalSeconds, frames,
            frames / Math.Max(0.001, stats.Elapsed.TotalSeconds),
            stats.GpuSamples.Count == 0 ? null : stats.GpuSamples.Average(x => x.GpuUtilizationPercent),
            stats.GpuSamples.Count == 0 ? null : stats.GpuSamples.Max(x => x.GpuMemoryUsedMiB));

    private static void LogStageStats(string stage, StageStats stats, long frames, ProcessResult result, Action<string> log)
    {
        var fps = frames / Math.Max(0.001, stats.Elapsed.TotalSeconds);
        var milliseconds = stats.Elapsed.TotalMilliseconds / Math.Max(1, frames);
        var cpuPercent = result.ProcessorTime.TotalSeconds / Math.Max(0.001, stats.Elapsed.TotalSeconds) /
            Math.Max(1, Environment.ProcessorCount) * 100;
        var processMetrics = L("CpuAverage", cpuPercent) +
            (result.PeakWorkingSetBytes > 0 ? L("PeakRam", result.PeakWorkingSetBytes / 1_048_576d) : string.Empty);
        if (stats.GpuSamples.Count == 0)
        {
            log(L("StageStats", stage, stats.Elapsed, frames, fps, milliseconds, processMetrics, L("GpuNotMeasured")));
            return;
        }

        log(L("StageStats", stage, stats.Elapsed, frames, fps, milliseconds, processMetrics,
            L("GpuStats", stats.GpuSamples.Average(x => x.GpuUtilizationPercent), stats.GpuSamples.Max(x => x.GpuMemoryUsedMiB))));
    }

    private static bool IsNoisyToolProgress(string line)
    {
        var value = line.Trim();
        return value.EndsWith('%') && double.TryParse(value.TrimEnd('%'), CultureInfo.InvariantCulture, out _);
    }

    private static string FormatCommand(string executable, IEnumerable<string> arguments)
        => $"\"{executable}\" " + string.Join(' ', arguments.Select(x => x.Contains(' ') ? $"\"{x}\"" : x));

    private static void LogWorkspaceDrive(string workspace, Action<string> log)
    {
        try
        {
            var root = Path.GetPathRoot(workspace);
            if (root is null) return;
            var drive = new DriveInfo(root);
            log(L("WorkspaceDriveLog", drive.Name, drive.DriveFormat, drive.AvailableFreeSpace / 1_073_741_824d));
        }
        catch (Exception ex)
        {
            log(L("DriveInfoFailed", ex.Message));
        }
    }

    private static string FindRifeModelDirectory(string exeDirectory)
    {
        var candidates = new[]
        {
            Path.Combine(exeDirectory, "models", "rife-v4.6"),
            Path.Combine(exeDirectory, "models", "rife-v4"),
            Path.Combine(exeDirectory, "rife-v4.6"),
            Path.Combine(exeDirectory, "rife-v4")
        };

        var found = candidates.FirstOrDefault(Directory.Exists);
        if (found is null)
            throw new DirectoryNotFoundException(L("RifeModelMissing"));
        return found;
    }

    private static bool ShouldPreScaleBeforeInterpolation(
        VideoJobSettings settings,
        VideoMetadata metadata,
        OutputPlan plan)
    {
        if (settings.PerformancePreset == PerformancePreset.Balanced ||
            settings.QualityPreset == QualityPreset.Highest)
            return false;

        var aiWidth = (long)metadata.Width * plan.AiScale;
        var aiHeight = (long)metadata.Height * plan.AiScale;
        return (long)plan.OutputWidth * plan.OutputHeight < aiWidth * aiHeight;
    }

    private static string BuildLogArchivePath(string workspaceRoot, string workspace)
    {
        var logs = Path.Combine(workspaceRoot, "Logs");
        var jobName = Path.GetFileName(workspace.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        return Path.Combine(logs, $"{jobName}.log");
    }

    private static bool TryArchiveLog(
        string sourcePath,
        string archivePath,
        StreamWriter writer,
        Action<string> uiLog)
    {
        try
        {
            writer.Flush();
            Directory.CreateDirectory(Path.GetDirectoryName(archivePath)!);
            File.Copy(sourcePath, archivePath, overwrite: true);
            uiLog(L("LogSaved", archivePath));
            return true;
        }
        catch (Exception ex)
        {
            uiLog(L("LogSaveFailed", ex.Message));
            return false;
        }
    }

    private static string CreateWorkspace(string root)
    {
        Directory.CreateDirectory(root);
        var name = $"{DateTime.Now:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}";
        return Directory.CreateDirectory(Path.Combine(root, name)).FullName;
    }

    private static long CountPng(string directory)
        => Directory.Exists(directory) ? Directory.EnumerateFiles(directory, "*.png").LongCount() : 0;

    private static bool HasAiStageArtifacts(string workspace, string lastCompletedStage)
        => StageRank(lastCompletedStage) >= StageRank("Upscaled") ||
           new[] { "upscaled_frames", "rife_input_frames", "interpolated_frames" }
               .Select(path => Path.Combine(workspace, path))
               .Any(path => Directory.Exists(path) && Directory.EnumerateFiles(path, "*.png").Any());

    private static bool CanReuseAiStage(
        JobManifest manifest,
        VideoJobSettings settings,
        RealEsrganExecutionPlan executionPlan)
    {
        if (manifest.RealEsrganModelName is not null && manifest.RealEsrganScale is not null &&
            manifest.RealEsrganUseTta is not null)
            return executionPlan.Matches(manifest);

        return RealEsrganModelSelector.LegacySelectionWasCompatible(settings, executionPlan.Scale);
    }

    private static void ValidateRealEsrganModelFiles(
        string modelDirectory,
        RealEsrganExecutionPlan executionPlan)
    {
        var scaleSuffix = executionPlan.ModelName == "realesr-animevideov3"
            ? $"-x{executionPlan.Scale}" : string.Empty;
        var basePath = Path.Combine(modelDirectory, executionPlan.ModelName + scaleSuffix);
        foreach (var extension in new[] { ".param", ".bin" })
        {
            if (!File.Exists(basePath + extension))
                throw new FileNotFoundException(
                    $"Real-ESRGAN model file is missing: {basePath + extension}");
        }
    }

    private static int StageRank(string stage) => stage switch
    {
        "FramesExtracted" => 1,
        "Upscaled" => 2,
        "Interpolated" => 3,
        "Completed" => 4,
        _ => 0
    };

    private static void EnsureSuccess(ProcessResult result, string stage)
    {
        if (result.ExitCode != 0)
            throw new InvalidOperationException(L("StageFailed", stage, result.ExitCode, result.StandardError));
    }

    private static void ValidateSettings(VideoJobSettings settings)
    {
        if (!File.Exists(settings.InputPath)) throw new FileNotFoundException(L("InputVideoMissing"), settings.InputPath);
        if (string.Equals(Path.GetFullPath(settings.InputPath), Path.GetFullPath(settings.OutputPath), StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException(L("OutputSameAsInput"), nameof(settings.OutputPath));
        if (!string.Equals(Path.GetExtension(settings.OutputPath), ".mp4", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException(L("Mp4Only"), nameof(settings.OutputPath));
        if (settings.RealEsrganGpuId is < 0 or > 15)
            throw new ArgumentOutOfRangeException(nameof(settings.RealEsrganGpuId));
        if (settings.RealEsrganTileSize is < 0 or > 4096 || settings.RealEsrganTileSize is > 0 and < 32)
            throw new ArgumentOutOfRangeException(nameof(settings.RealEsrganTileSize), L("TileRangeError"));
        if (settings.RealEsrganLoadThreads is < 1 or > 16 || settings.RealEsrganProcessThreads is < 1 or > 16 || settings.RealEsrganSaveThreads is < 1 or > 16)
            throw new ArgumentOutOfRangeException(nameof(settings), L("ThreadRangeError"));
    }

    private static (int Width, int Height) GetTargetDimensions(VideoMetadata metadata, OutputResolutionMode mode)
    {
        return mode switch
        {
            OutputResolutionMode.Original => (metadata.Width, metadata.Height),
            OutputResolutionMode.FullHd => FitWithin(metadata.Width, metadata.Height, 1920, 1080),
            OutputResolutionMode.QuadHd => FitWithin(metadata.Width, metadata.Height, 2560, 1440),
            OutputResolutionMode.UltraHd => FitWithin(metadata.Width, metadata.Height, 3840, 2160),
            OutputResolutionMode.Scale4x => (metadata.Width * 4, metadata.Height * 4),
            _ => (metadata.Width * 2, metadata.Height * 2)
        };
    }

    private static (int Width, int Height) FitWithin(int width, int height, int maxWidth, int maxHeight)
    {
        var ratio = Math.Min((double)maxWidth / width, (double)maxHeight / height);
        var targetWidth = Math.Max(2, (int)Math.Round(width * ratio / 2) * 2);
        var targetHeight = Math.Max(2, (int)Math.Round(height * ratio / 2) * 2);
        return (targetWidth, targetHeight);
    }

    private static void TryDeleteDirectory(string directory, Action<string> log)
    {
        try
        {
            Directory.Delete(directory, recursive: true);
        }
        catch (Exception ex)
        {
            log(L("DeleteWorkspaceFailed", ex.Message));
        }
    }

    private static string L(string key, params object?[] arguments)
        => LocalizationService.T(key, arguments);
}
