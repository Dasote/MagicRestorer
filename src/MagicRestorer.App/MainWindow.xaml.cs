using Microsoft.Win32;
using MagicRestorer.Models;
using MagicRestorer.Services;
using System.Diagnostics;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace MagicRestorer;

public partial class MainWindow : Window
{
    private readonly ToolLocator _toolLocator = new();
    private readonly VideoProbeService _probeService;
    private readonly PipelineService _pipelineService;
    private readonly DisplayService _displayService = new();
    private readonly UserSettingsService _userSettingsService = new();
    private readonly OutputPlanningService _planningService = new();
    private readonly ProcessingEstimateService _estimateService = new();
    private readonly ToolUpdateService _toolUpdateService;
    private readonly List<DisplayInfo> _displays = new();
    private UserSettings _userSettings = new();
    private bool _applyingRecommendations = true;
    private bool _resolutionManuallyChanged;
    private bool _fpsManuallyChanged;
    private bool _aspectManuallyChanged;
    private bool _updatingRangeControls;
    private CancellationTokenSource? _toolUpdateCancellation;
    private CancellationTokenSource? _cancellation;
    private CancellationTokenSource? _probeCancellation;
    private VideoMetadata? _metadata;
    private VideoJobSettings? _pendingResumeSettings;
    private JobHistoryWindow? _historyWindow;
    private InterruptedJobsWindow? _interruptedJobsWindow;

    public MainWindow()
    {
        _userSettings = _userSettingsService.Load();
        LocalizationService.Apply(_userSettings.Language);
        InitializeComponent();
        AddHandler(DragOverEvent, new DragEventHandler(Window_DragOver), handledEventsToo: true);
        AddHandler(DropEvent, new DragEventHandler(Window_Drop), handledEventsToo: true);
        _probeService = new VideoProbeService(_toolLocator);
        _pipelineService = new PipelineService(_toolLocator, _probeService);
        _toolUpdateService = new ToolUpdateService(_toolLocator);
        SourceInitialized += (_, _) => EnableDarkTitleBar();
        InitializeDisplaysAndSettings();
        AppendLog(L("AppStarted"));
        foreach (var display in _displays)
        {
            var hdr = display.IsHdrEnabled == true ? L("HdrEnabled") : display.IsHdrSupported == true ? L("HdrSupported") : L("HdrUnknown");
            AppendLog(L("MonitorDetected", display.ToDisplayString(), display.WorkAreaWidth, display.WorkAreaHeight, hdr));
        }
        AppendLog(L("DropInstruction"));
        Loaded += async (_, _) =>
        {
            RefreshRecoverableJobs();
            await CheckToolUpdatesAsync(showDialog: false);
        };
        Closing += MainWindow_Closing;
    }

    private async void BrowseInput_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = L("InputDialogTitle"),
            Filter = L("VideoFilter")
        };

        if (dialog.ShowDialog(this) == true)
        {
            await SetInputFileAsync(dialog.FileName);
        }
    }

    private void BrowseOutput_Click(object sender, RoutedEventArgs e)
    {
        var suggested = string.IsNullOrWhiteSpace(OutputPathTextBox.Text)
            ? "restored.mp4"
            : Path.GetFileName(OutputPathTextBox.Text);

        var dialog = new SaveFileDialog
        {
            Title = L("OutputDialogTitle"),
            Filter = L("Mp4Filter"),
            DefaultExt = ".mp4",
            AddExtension = true,
            FileName = suggested
        };

        if (dialog.ShowDialog(this) == true)
        {
            OutputPathTextBox.Text = dialog.FileName;
        }
    }

    private void BrowseWorkspace_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = L("WorkspaceDialogTitle"),
            InitialDirectory = Directory.Exists(WorkspaceRootTextBox.Text)
                ? WorkspaceRootTextBox.Text
                : WorkspaceStorageService.GetPreferredRoot(),
            Multiselect = false
        };
        if (dialog.ShowDialog(this) != true) return;
        WorkspaceRootTextBox.Text = Path.GetFullPath(dialog.FolderName);
        SaveUserSettings();
        RefreshRecoverableJobs();
    }

    private void WorkspaceRoot_LostFocus(object sender, RoutedEventArgs e)
    {
        if (_applyingRecommendations || string.IsNullOrWhiteSpace(WorkspaceRootTextBox.Text)) return;
        try
        {
            WorkspaceRootTextBox.Text = WorkspaceStorageService.ResolveRoot(WorkspaceRootTextBox.Text);
            SaveUserSettings();
            RefreshRecoverableJobs();
        }
        catch
        {
            // Full validation and a user-facing message are provided when a job starts.
        }
    }

    private async Task SetInputFileAsync(string filePath)
    {
        if (_cancellation is not null) return;

        if (!File.Exists(filePath))
        {
            MessageBox.Show(this, L("VideoNotFound"), "Magic Restorer",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        InputPathTextBox.Text = filePath;
        OutputPathTextBox.Text = BuildDefaultOutputPath(filePath, preview: false);
        MetadataTextBlock.Text = L("Analyzing");
        AppendLog(L("InputLog", filePath));

        _probeCancellation?.Cancel();
        _probeCancellation?.Dispose();
        _probeCancellation = new CancellationTokenSource();
        var probeCancellation = _probeCancellation;

        try
        {
            var metadata = await _probeService.ProbeAsync(filePath, probeCancellation.Token);
            if (!string.Equals(InputPathTextBox.Text, filePath, StringComparison.OrdinalIgnoreCase)) return;
            _metadata = metadata;
            MetadataTextBlock.Text = _metadata.ToDisplayString();
            InitializeRangeControls(_metadata.DurationSeconds);
            DeinterlaceCheckBox.IsChecked = _metadata.IsInterlaced;
            if (AutoRecommendCheckBox.IsChecked == true)
                ApplyRecommendedSettings(force: false);
            UpdateEstimate();
            AppendLog(L("AnalysisCompleted", _metadata.ToDisplayString()));
        }
        catch (OperationCanceledException)
        {
            AppendLog(L("AnalysisCancelled"));
        }
        catch (Exception ex)
        {
            _metadata = null;
            MetadataTextBlock.Text = L("AnalysisFailed");
            AppendLog(L("AnalysisError", ex.Message));
        }
        finally
        {
            if (ReferenceEquals(_probeCancellation, probeCancellation))
            {
                _probeCancellation.Dispose();
                _probeCancellation = null;
            }
        }
    }

    private async void Preview_Click(object sender, RoutedEventArgs e)
    {
        if (!ValidateInput()) return;
        OutputPathTextBox.Text = BuildDefaultOutputPath(InputPathTextBox.Text, preview: true);
        await RunPipelineAsync(previewOnly: true);
    }

    private async void Start_Click(object sender, RoutedEventArgs e)
    {
        if (!ValidateInput()) return;
        await RunPipelineAsync(previewOnly: false);
    }

    private async Task RunPipelineAsync(bool previewOnly)
    {
        if (_cancellation is not null) return;
        var pendingResume = _pendingResumeSettings;

        if (File.Exists(OutputPathTextBox.Text))
        {
            var overwrite = MessageBox.Show(this,
                L("OverwriteQuestion"),
                "Magic Restorer", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (overwrite != MessageBoxResult.Yes)
            {
                _pendingResumeSettings = null;
                return;
            }
        }

        var tools = _toolLocator.ResolveAll();
        var requestedFpsMode = pendingResume?.FrameRateMode ?? GetFpsMode();
        var missing = tools.GetMissingFor(doubleFps: requestedFpsMode != FrameRateMode.Keep);
        if (missing.Count > 0)
        {
            MessageBox.Show(this, string.Join(Environment.NewLine, missing),
                L("MissingToolsTitle"), MessageBoxButton.OK, MessageBoxImage.Warning);
            AppendLog(L("MissingToolsLog", string.Join(" / ", missing)));
            _pendingResumeSettings = null;
            return;
        }

        var selectedRange = GetRangeSelection();
        var settings = pendingResume ?? new VideoJobSettings
        {
            InputPath = InputPathTextBox.Text,
            OutputPath = OutputPathTextBox.Text,
            ModelPreset = GetModelPreset(),
            QualityPreset = GetQualityPreset(),
            PerformancePreset = GetPerformancePreset(),
            OutputResolution = GetOutputResolution(),
            FrameRateMode = GetFpsMode(),
            AspectRatioMode = GetAspectRatioMode(),
            MonitorWidth = GetSelectedDisplay().PixelWidth,
            MonitorHeight = GetSelectedDisplay().PixelHeight,
            MonitorRefreshRate = GetSelectedDisplay().RefreshRate,
            CustomWidth = ParseValueOrDefault(CustomWidthTextBox.Text, 1920),
            CustomHeight = ParseValueOrDefault(CustomHeightTextBox.Text, 1080),
            CustomFramesPerSecond = ParseDoubleOrDefault(CustomFpsTextBox.Text, 60),
            Deinterlace = DeinterlaceCheckBox.IsChecked == true,
            Denoise = DenoiseCheckBox.IsChecked == true,
            ProtectSceneChanges = ProtectSceneChangesCheckBox.IsChecked == true,
            PreviewOnly = previewOnly,
            PreviewSeconds = 10,
            RangeEnabled = selectedRange.Enabled,
            RangeStartSeconds = selectedRange.Start,
            RangeEndSeconds = selectedRange.End,
            KeepWorkspace = KeepWorkspaceCheckBox.IsChecked == true,
            WorkspaceRootPath = WorkspaceRootTextBox.Text,
            RealEsrganGpuId = ParseTuningValue(GpuIdTextBox, L("GpuNumber"), 0, 15),
            RealEsrganTileSize = ParseTuningValue(TileSizeTextBox, L("TileSize"), 0, 4096),
            RealEsrganLoadThreads = ParseTuningValue(LoadThreadsTextBox, L("LoadThreads"), 1, 16),
            RealEsrganProcessThreads = ParseTuningValue(ProcessThreadsTextBox, L("ProcessThreads"), 1, 16),
            RealEsrganSaveThreads = ParseTuningValue(SaveThreadsTextBox, L("SaveThreads"), 1, 16)
        };
        _pendingResumeSettings = null;

        _cancellation = new CancellationTokenSource();
        SetRunningState(true);
        LogTextBox.Clear();
        AppendLog(previewOnly ? L("PreviewStarted") : L("FullStarted"));

        var progress = new Progress<PipelineProgress>(p =>
        {
            ProgressBar.Value = Math.Clamp(p.Percent, 0, 100);
            ProgressTextBlock.Text = p.EstimatedRemaining is null
                ? $"{p.Stage}  {p.Percent:0}%"
                : L("ProgressWithRemaining", p.Stage, p.Percent, FormatRemaining(p.EstimatedRemaining.Value));
            if (!string.IsNullOrWhiteSpace(p.Message)) AppendLog(p.Message);
        });

        try
        {
            var result = await _pipelineService.ExecuteDetailedAsync(
                settings, progress, AppendLog, _cancellation.Token);

            ProgressBar.Value = 100;
            ProgressTextBlock.Text = L("CompletedProgress");
            AppendLog(L("OutputCompleted", result.OutputPath));
            var stageSummary = string.Join(Environment.NewLine, result.Stages.Select(stage =>
                L("CompletedStageSummary", stage.Stage, TimeSpan.FromSeconds(stage.ElapsedSeconds),
                    stage.FramesPerSecond, stage.AverageGpuPercent is null ? L("Unknown") : $"{stage.AverageGpuPercent:0.0}%")));
            var completionSummary = L("CompletedSummary", result.OutputPath, result.TotalElapsed,
                result.OutputWidth, result.OutputHeight, result.OutputFramesPerSecond,
                result.OutputBytes / 1_073_741_824d,
                L("CompletedRangeSummary", VideoRangeService.FormatTimecode(result.RangeStartSeconds),
                    VideoRangeService.FormatTimecode(result.RangeStartSeconds + result.RangeDurationSeconds)),
                stageSummary);
            MessageBox.Show(this, completionSummary, "Magic Restorer",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (OperationCanceledException)
        {
            ProgressTextBlock.Text = L("CancelledProgress");
            AppendLog(L("CancelledLog"));
        }
        catch (Exception ex)
        {
            ProgressTextBlock.Text = L("ErrorProgress");
            AppendLog(L("ErrorLog", ex));
            MessageBox.Show(this,
                L("FailureMessage", ex.Message),
                "Magic Restorer", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            _cancellation.Dispose();
            _cancellation = null;
            SetRunningState(false);
            RefreshRecoverableJobs();
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        _cancellation?.Cancel();
        AppendLog(L("CancelRequested"));
    }

    private void VerifyTools_Click(object sender, RoutedEventArgs e)
    {
        var tools = _toolLocator.ResolveAll();
        var message = tools.ToDisplayString();
        AppendLog(message.Replace(Environment.NewLine, " | "));
        MessageBox.Show(this, message, L("ToolCheckTitle"), MessageBoxButton.OK,
            tools.GetMissingFor(doubleFps: true).Count == 0 ? MessageBoxImage.Information : MessageBoxImage.Warning);
    }

    private async void ToolUpdate_Click(object sender, RoutedEventArgs e)
        => await CheckToolUpdatesAsync(showDialog: true);

    private void History_Click(object sender, RoutedEventArgs e)
    {
        if (_historyWindow is not null)
        {
            _historyWindow.Activate();
            return;
        }
        try
        {
            var selectedRoot = WorkspaceStorageService.ResolveRoot(WorkspaceRootTextBox.Text);
            _historyWindow = new JobHistoryWindow(new[]
            {
                selectedRoot,
                WorkspaceStorageService.LegacyDefaultRoot
            })
            {
                Owner = this
            };
            _historyWindow.Closed += (_, _) =>
            {
                _historyWindow = null;
                RefreshRecoverableJobs();
            };
            _historyWindow.Show();
        }
        catch (Exception ex)
        {
            _historyWindow = null;
            AppendLog(L("HistoryOpenFailed", ex.Message));
            MessageBox.Show(this, L("HistoryOpenFailed", ex.Message), "Magic Restorer",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void ResumeJob_Click(object sender, RoutedEventArgs e)
    {
        var job = CreateRecoveryService().FindRecoverable().FirstOrDefault();
        if (job?.Settings is null)
        {
            RefreshRecoverableJobs();
            MessageBox.Show(this, L("NoRecoverableJob"), "Magic Restorer",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (!File.Exists(job.Settings.InputPath))
        {
            MessageBox.Show(this, L("RecoverySourceMissing", job.Settings.InputPath),
                "Magic Restorer", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var detail = L("RecoveryDetail", job.Settings.InputPath, job.Settings.OutputPath,
            job.LastCompletedStage, job.UpdatedAt.LocalDateTime.ToString("g"));
        if (!string.IsNullOrWhiteSpace(job.LastError)) detail += L("PreviousStatus", job.LastError);
        var answer = MessageBox.Show(this, L("RecoveryQuestion", detail),
            L("RecoveryTitle"), MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes) return;

        job.Settings.ResumeWorkspace = job.WorkspacePath;
        _pendingResumeSettings = job.Settings;
        InputPathTextBox.Text = job.Settings.InputPath;
        OutputPathTextBox.Text = job.Settings.OutputPath;
        if (!string.IsNullOrWhiteSpace(job.Settings.WorkspaceRootPath))
            WorkspaceRootTextBox.Text = job.Settings.WorkspaceRootPath;
        ApplyRangeSettings(job.Settings);
        await RunPipelineAsync(job.Settings.PreviewOnly);
    }

    private void ManageInterruptedJobs_Click(object sender, RoutedEventArgs e)
    {
        if (_interruptedJobsWindow is not null)
        {
            _interruptedJobsWindow.Activate();
            return;
        }
        try
        {
            var selectedRoot = WorkspaceStorageService.ResolveRoot(WorkspaceRootTextBox.Text);
            _interruptedJobsWindow = new InterruptedJobsWindow(new[]
            {
                selectedRoot,
                WorkspaceStorageService.LegacyDefaultRoot
            })
            {
                Owner = this
            };
            _interruptedJobsWindow.JobsChanged += (_, _) => RefreshRecoverableJobs();
            _interruptedJobsWindow.Closed += (_, _) =>
            {
                _interruptedJobsWindow = null;
                RefreshRecoverableJobs();
            };
            _interruptedJobsWindow.Show();
        }
        catch (Exception ex)
        {
            _interruptedJobsWindow = null;
            MessageBox.Show(this, L("DeleteJobFailed", ex.Message), L("InterruptedJobsTitle"),
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private JobRecoveryService CreateRecoveryService()
    {
        var selectedRoot = WorkspaceStorageService.ResolveRoot(WorkspaceRootTextBox?.Text);
        return new JobRecoveryService(new[]
        {
            selectedRoot,
            WorkspaceStorageService.LegacyDefaultRoot
        });
    }

    private void RefreshRecoverableJobs()
    {
        if (ResumeJobButton is null) return;
        int count;
        try { count = CreateRecoveryService().FindRecoverable().Count; }
        catch { count = 0; }
        ResumeJobButton.Content = count > 0 ? L("ResumeJobCount", count) : FindResource("ResumeJobButton");
        ResumeJobButton.IsEnabled = count > 0 && _cancellation is null;
        ManageInterruptedJobsButton.IsEnabled = count > 0 && _cancellation is null;
        if (count > 0) AppendLog(L("RecoverableCount", count));
    }

    private void MainWindow_Closing(object? sender, CancelEventArgs e)
    {
        if (_cancellation is not null)
        {
            var answer = MessageBox.Show(this,
                L("ClosingQuestion"),
                "Magic Restorer", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (answer != MessageBoxResult.Yes)
            {
                e.Cancel = true;
                return;
            }
            _cancellation.Cancel();
        }
        _toolUpdateCancellation?.Cancel();
        _probeCancellation?.Cancel();
    }

    private async Task CheckToolUpdatesAsync(bool showDialog)
    {
        if (_toolUpdateCancellation is not null) return;
        _toolUpdateCancellation = new CancellationTokenSource(TimeSpan.FromSeconds(35));
        ToolUpdateButton.IsEnabled = false;
        ToolUpdateStatusTextBlock.Text = L("UpdateChecking");
        ToolUpdateStatusTextBlock.Foreground = System.Windows.Media.Brushes.DimGray;
        try
        {
            var report = await _toolUpdateService.CheckAsync(_toolUpdateCancellation.Token);
            var updateCount = report.Results.Count(x => x.State == ToolUpdateState.UpdateAvailable);
            var errorCount = report.Results.Count(x => x.State == ToolUpdateState.Error);
            if (updateCount > 0)
            {
                ToolUpdateStatusTextBlock.Text = L("UpdateAvailable", updateCount);
                ToolUpdateStatusTextBlock.Foreground = System.Windows.Media.Brushes.DarkOrange;
            }
            else if (errorCount > 0)
            {
                ToolUpdateStatusTextBlock.Text = L("UpdateErrors", errorCount);
            }
            else
            {
                ToolUpdateStatusTextBlock.Text = L("UpdateLatest");
                ToolUpdateStatusTextBlock.Foreground = System.Windows.Media.Brushes.DarkGreen;
            }

            foreach (var result in report.Results)
                AppendLog(L("UpdateLog", result.ToolName, result.InstalledVersion,
                    result.LatestVersion ?? L("Unknown"), result.Message, result.OfficialSourceUrl));

            if (showDialog)
            {
                var message = string.Join(Environment.NewLine + Environment.NewLine, report.Results.Select(result =>
                    L("UpdateItem", result.ToolName, result.InstalledVersion,
                        result.LatestVersion ?? L("Unavailable"), result.Message, result.OfficialSourceUrl)));
                message += L("UpdateFooter");
                MessageBox.Show(this, message, L("UpdateTitle"), MessageBoxButton.OK,
                    updateCount > 0 ? MessageBoxImage.Information : errorCount > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
            }
        }
        catch (OperationCanceledException)
        {
            ToolUpdateStatusTextBlock.Text = L("UpdateTimeout");
            AppendLog(L("UpdateTimeoutLog"));
        }
        catch (Exception ex)
        {
            ToolUpdateStatusTextBlock.Text = L("UpdateFailed");
            AppendLog(L("UpdateFailedLog", ex.Message));
        }
        finally
        {
            _toolUpdateCancellation.Dispose();
            _toolUpdateCancellation = null;
            ToolUpdateButton.IsEnabled = true;
        }
    }

    private void OpenOutputFolder_Click(object sender, RoutedEventArgs e)
    {
        var path = OutputPathTextBox.Text;
        var directory = string.IsNullOrWhiteSpace(path) ? null : Path.GetDirectoryName(path);
        if (directory is null || !Directory.Exists(directory))
        {
            MessageBox.Show(this, L("OutputFolderMissing"), "Magic Restorer",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        Process.Start(new ProcessStartInfo("explorer.exe", directory) { UseShellExecute = true });
    }

    private void Window_DragOver(object sender, DragEventArgs e)
    {
        var acceptsFiles = e.Data.GetDataPresent(DataFormats.FileDrop);
        e.Effects = acceptsFiles
            ? DragDropEffects.Copy
            : DragDropEffects.None;
        SetDropZoneActive(acceptsFiles);
        e.Handled = true;
    }

    private void Window_DragLeave(object sender, DragEventArgs e)
        => SetDropZoneActive(false);

    private async void Window_Drop(object sender, DragEventArgs e)
    {
        SetDropZoneActive(false);
        if (e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
        {
            await SetInputFileAsync(files[0]);
        }
    }

    private void SetDropZoneActive(bool active)
    {
        if (DropZoneOutline is null || DropZoneBorder is null) return;
        DropZoneOutline.Stroke = (Brush)FindResource(active ? "AccentBrush" : "BorderBrush");
        DropZoneOutline.StrokeThickness = active ? 2.5 : 1.5;
        DropZoneBorder.Background = (Brush)FindResource(active ? "ControlHoverBrush" : "PanelBackgroundAltBrush");
    }

    private void EnableDarkTitleBar()
    {
        var handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero) return;
        var enabled = 1;
        if (DwmSetWindowAttribute(handle, 20, ref enabled, sizeof(int)) != 0)
            _ = DwmSetWindowAttribute(handle, 19, ref enabled, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr windowHandle, int attribute,
        ref int attributeValue, int attributeSize);

    private bool ValidateInput()
    {
        if (_cancellation is not null)
        {
            MessageBox.Show(this, L("AlreadyRunning"), "Magic Restorer");
            return false;
        }

        if (!File.Exists(InputPathTextBox.Text))
        {
            MessageBox.Show(this, L("SelectInput"), "Magic Restorer",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        if (string.IsNullOrWhiteSpace(OutputPathTextBox.Text))
        {
            MessageBox.Show(this, L("OutputRequired"), "Magic Restorer",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        if (string.IsNullOrWhiteSpace(WorkspaceRootTextBox.Text))
        {
            MessageBox.Show(this, L("WorkspaceRequired"), "Magic Restorer",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        try
        {
            if (RangeEnabledCheckBox.IsChecked == true)
            {
                if (_metadata is null) throw new ArgumentException(L("RangeMetadataRequired"));
                _ = VideoRangeService.Resolve(BuildPlanningSettings(), _metadata);
            }
            var workspace = WorkspaceStorageService.PrepareRoot(WorkspaceRootTextBox.Text);
            WorkspaceRootTextBox.Text = workspace.Path;
            AppendLog(L("WorkspaceVerified", workspace.Path, workspace.AvailableFreeBytes / 1_073_741_824d));
            _ = ParseTuningValue(GpuIdTextBox, L("GpuNumber"), 0, 15);
            _ = ParseTuningValue(TileSizeTextBox, L("TileSize"), 0, 4096);
            _ = ParseTuningValue(LoadThreadsTextBox, L("LoadThreads"), 1, 16);
            _ = ParseTuningValue(ProcessThreadsTextBox, L("ProcessThreads"), 1, 16);
            _ = ParseTuningValue(SaveThreadsTextBox, L("SaveThreads"), 1, 16);
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, ex.Message, L("SettingsCheckTitle"), MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        return true;
    }

    private void SetRunningState(bool running)
    {
        StartButton.IsEnabled = !running;
        PreviewButton.IsEnabled = !running;
        CancelButton.IsEnabled = running;
        ModelComboBox.IsEnabled = !running;
        QualityPresetComboBox.IsEnabled = !running;
        PerformancePresetComboBox.IsEnabled = !running;
        OutputResolutionComboBox.IsEnabled = !running;
        FpsComboBox.IsEnabled = !running;
        InputPathTextBox.IsEnabled = !running;
        OutputPathTextBox.IsEnabled = !running;
        WorkspaceRootTextBox.IsEnabled = !running;
        BrowseWorkspaceButton.IsEnabled = !running;
        DeinterlaceCheckBox.IsEnabled = !running;
        DenoiseCheckBox.IsEnabled = !running;
        ProtectSceneChangesCheckBox.IsEnabled = !running;
        KeepWorkspaceCheckBox.IsEnabled = !running;
        DisplayComboBox.IsEnabled = !running;
        AspectRatioComboBox.IsEnabled = !running;
        RestoreRecommendedButton.IsEnabled = !running;
        AutoRecommendCheckBox.IsEnabled = !running;
        CustomWidthTextBox.IsEnabled = !running;
        CustomHeightTextBox.IsEnabled = !running;
        CustomFpsTextBox.IsEnabled = !running;
        GpuIdTextBox.IsEnabled = !running;
        TileSizeTextBox.IsEnabled = !running;
        LoadThreadsTextBox.IsEnabled = !running;
        ProcessThreadsTextBox.IsEnabled = !running;
        SaveThreadsTextBox.IsEnabled = !running;
        LanguageButton.IsEnabled = !running;
        HistoryButton.IsEnabled = !running;
        RangeEnabledCheckBox.IsEnabled = !running && _metadata is not null;
        RangeStartTextBox.IsEnabled = !running && RangeEnabledCheckBox.IsChecked == true;
        RangeEndTextBox.IsEnabled = !running && RangeEnabledCheckBox.IsChecked == true;
        RangeStartSlider.IsEnabled = !running && RangeEnabledCheckBox.IsChecked == true;
        RangeEndSlider.IsEnabled = !running && RangeEnabledCheckBox.IsChecked == true;
        var recoverableCount = 0;
        try { recoverableCount = CreateRecoveryService().FindRecoverable().Count; } catch { }
        ResumeJobButton.IsEnabled = !running && recoverableCount > 0;
        ManageInterruptedJobsButton.IsEnabled = !running && recoverableCount > 0;
    }

    private void AppendLog(string message)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => AppendLog(message));
            return;
        }

        LogTextBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
        LogTextBox.ScrollToEnd();
    }

    private static int ParseTuningValue(TextBox textBox, string name, int minimum, int maximum)
    {
        if (int.TryParse(textBox.Text, out var value) && value >= minimum && value <= maximum)
            return value;
        throw new ArgumentException(L("TuningRange", name, minimum, maximum));
    }

    private static string BuildDefaultOutputPath(string inputPath, bool preview)
    {
        var directory = preview
            ? GetPreviewDirectory()
            : Path.GetDirectoryName(inputPath) ?? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        var name = Path.GetFileNameWithoutExtension(inputPath);
        var suffix = preview ? "_magic_preview" : "_magic_restored";
        return Path.Combine(directory, name + suffix + ".mp4");
    }

    private static string GetPreviewDirectory()
    {
        var videos = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
        if (string.IsNullOrWhiteSpace(videos))
            videos = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        return Path.Combine(videos, "MagicRestorer", "Previews");
    }

    private UpscaleModelPreset GetModelPreset()
    {
        var tag = (ModelComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString();
        return tag switch { "Anime" => UpscaleModelPreset.Anime, "Game" => UpscaleModelPreset.Game, _ => UpscaleModelPreset.General };
    }

    private QualityPreset GetQualityPreset()
    {
        var tag = (QualityPresetComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString();
        return Enum.TryParse<QualityPreset>(tag, out var preset) ? preset : QualityPreset.High;
    }

    private PerformancePreset GetPerformancePreset()
    {
        var tag = (PerformancePresetComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString();
        return Enum.TryParse<PerformancePreset>(tag, out var preset) ? preset : PerformancePreset.Balanced;
    }

    private OutputResolutionMode GetOutputResolution()
    {
        var tag = (OutputResolutionComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString();
        return Enum.TryParse<OutputResolutionMode>(tag, out var mode)
            ? mode
            : OutputResolutionMode.Scale2x;
    }

    private FrameRateMode GetFpsMode()
    {
        var tag = (FpsComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString();
        return Enum.TryParse<FrameRateMode>(tag, out var mode) ? mode : FrameRateMode.Target60;
    }

    private AspectRatioMode GetAspectRatioMode()
    {
        var tag = (AspectRatioComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString();
        return Enum.TryParse<AspectRatioMode>(tag, out var mode) ? mode : AspectRatioMode.Fit;
    }

    private void Settings_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_applyingRecommendations)
        {
            if (ReferenceEquals(sender, OutputResolutionComboBox)) _resolutionManuallyChanged = true;
            if (ReferenceEquals(sender, FpsComboBox)) _fpsManuallyChanged = true;
            if (ReferenceEquals(sender, AspectRatioComboBox)) _aspectManuallyChanged = true;
            SaveUserSettings();
        }
        UpdateCustomControlState();
        UpdateEstimate();
    }

    private void UpdateEstimate()
    {
        if (_metadata is null || EstimateTextBlock is null) return;
        var settings = BuildPlanningSettings();
        var plan = _planningService.CreatePlan(_metadata, GetSelectedDisplay(), settings);
        var width = plan.OutputWidth;
        var height = plan.OutputHeight;
        var estimate = _estimateService.Calculate(_metadata, plan, settings);
        IReadOnlyList<JobHistoryEntry> history;
        try
        {
            history = new JobHistoryService().Load(new[]
            {
                WorkspaceStorageService.ResolveRoot(WorkspaceRootTextBox.Text),
                WorkspaceStorageService.LegacyDefaultRoot
            });
        }
        catch { history = Array.Empty<JobHistoryEntry>(); }
        var calibration = _estimateService.Calibrate(history, settings);
        var estimatedSeconds = estimate.Seconds * calibration.Factor;
        var estimatedMinutes = Math.Max(0.1, estimatedSeconds / 60.0);
        var estimatedGb = estimate.WorkspaceBytes / 1024d / 1024d / 1024d;
        var recommendation = _metadata.Width >= 1920 && GetOutputResolution() is OutputResolutionMode.Scale2x or OutputResolutionMode.Scale4x
            ? L("EstimateHighResolution")
            : string.Empty;
        if (calibration.SampleCount > 0)
            recommendation += L("EstimateCalibrated", calibration.SampleCount, calibration.Factor);

        var warning = string.IsNullOrWhiteSpace(plan.Warning) ? string.Empty : L("WarningPrefix", plan.Warning);
        EstimateTextBlock.Text = L("Estimate", _metadata.Width, _metadata.Height, _metadata.FramesPerSecond,
            width, height, plan.OutputFramesPerSecond, plan.PixelRatio, plan.FrameRatio,
            estimatedMinutes, estimatedMinutes * 1.8, estimatedGb,
            GetModelPreset() == UpscaleModelPreset.Anime ? "Real-ESRGAN Anime" : "Real-ESRGAN General",
            GetQualityPreset(), GetPerformancePreset(), plan.NeedsInterpolation ? "RIFE v4.6" : L("None"),
            plan.ResolutionAdvice, plan.FrameRateAdvice, warning + recommendation);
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

    private void InitializeDisplaysAndSettings()
    {
        if (string.IsNullOrWhiteSpace(_userSettings.WorkspaceRootPath))
            _userSettings.WorkspaceRootPath = WorkspaceStorageService.GetPreferredRoot();
        _displays.AddRange(_displayService.GetConnectedDisplays());
        if (_displays.Count == 0)
        {
            _displays.Add(new DisplayInfo
            {
                Id = "fallback",
                DeviceName = "fallback",
                DisplayName = L("FallbackMonitor"),
                IsPrimary = true,
                PixelWidth = 1920,
                PixelHeight = 1080,
                RefreshRate = 60,
                ScalePercent = 100,
                WorkAreaWidth = 1920,
                WorkAreaHeight = 1040
            });
        }

        _applyingRecommendations = true;
        DisplayComboBox.ItemsSource = _displays;
        DisplayComboBox.SelectedItem = _displays.FirstOrDefault(x =>
            x.Id.Equals(_userSettings.SelectedDisplayId, StringComparison.OrdinalIgnoreCase))
            ?? _displays.FirstOrDefault(x => x.IsPrimary)
            ?? _displays[0];
        RebuildResolutionItems();
        SelectByTag(OutputResolutionComboBox, _userSettings.OutputResolution.ToString());
        SelectByTag(FpsComboBox, _userSettings.FrameRateMode.ToString());
        SelectByTag(AspectRatioComboBox, _userSettings.AspectRatioMode.ToString());
        SelectByTag(QualityPresetComboBox, _userSettings.QualityPreset.ToString());
        SelectByTag(PerformancePresetComboBox, _userSettings.PerformancePreset.ToString());
        CustomWidthTextBox.Text = _userSettings.CustomWidth.ToString();
        CustomHeightTextBox.Text = _userSettings.CustomHeight.ToString();
        CustomFpsTextBox.Text = _userSettings.CustomFramesPerSecond.ToString("0.###");
        WorkspaceRootTextBox.Text = WorkspaceStorageService.ResolveRoot(_userSettings.WorkspaceRootPath);
        AutoRecommendCheckBox.IsChecked = _userSettings.AutoApplyRecommendations;
        ProtectSceneChangesCheckBox.IsChecked = _userSettings.ProtectSceneChanges;
        _resolutionManuallyChanged = !_userSettings.AutoApplyRecommendations;
        _fpsManuallyChanged = !_userSettings.AutoApplyRecommendations;
        _aspectManuallyChanged = !_userSettings.AutoApplyRecommendations;
        _applyingRecommendations = false;
        UpdateCustomControlState();
    }

    private void RebuildResolutionItems()
    {
        var display = GetSelectedDisplay();
        var previous = GetOutputResolution();
        _applyingRecommendations = true;
        OutputResolutionComboBox.Items.Clear();
        OutputResolutionComboBox.Items.Add(new ComboBoxItem
        {
            Content = L("MonitorResolution", display.PixelWidth, display.PixelHeight),
            Tag = "Monitor"
        });
        var seen = new HashSet<(int, int)> { (display.PixelWidth, display.PixelHeight) };
        foreach (var item in new[]
                 {
                     (1920, 1080, "1920×1080" , "FullHd"),
                     (2560, 1440, "2560×1440", "QuadHd"),
                     (3840, 2160, L("Resolution4K"), "UltraHd")
                 })
        {
            if (seen.Add((item.Item1, item.Item2)))
                OutputResolutionComboBox.Items.Add(new ComboBoxItem { Content = item.Item3, Tag = item.Item4 });
        }
        OutputResolutionComboBox.Items.Add(new ComboBoxItem { Content = L("SameAsSource"), Tag = "Original" });
        OutputResolutionComboBox.Items.Add(new ComboBoxItem { Content = L("Custom"), Tag = "Custom" });
        SelectByTag(OutputResolutionComboBox, previous.ToString());
        if (OutputResolutionComboBox.SelectedIndex < 0) OutputResolutionComboBox.SelectedIndex = 0;
        _applyingRecommendations = false;
    }

    private DisplayInfo GetSelectedDisplay()
        => DisplayComboBox.SelectedItem as DisplayInfo
           ?? _displays.FirstOrDefault(x => x.IsPrimary)
           ?? _displays.First();

    private void ApplyRecommendedSettings(bool force)
    {
        _applyingRecommendations = true;
        var recommendation = _metadata is null
            ? new RecommendedOutputSettings(OutputResolutionMode.Monitor, FrameRateMode.Target60,
                AspectRatioMode.Fit, string.Empty, string.Empty)
            : _planningService.Recommend(_metadata, GetSelectedDisplay(), GetModelPreset());
        if (force || !_resolutionManuallyChanged) SelectByTag(OutputResolutionComboBox, recommendation.ResolutionMode.ToString());
        if (force || !_fpsManuallyChanged) SelectByTag(FpsComboBox, recommendation.FrameRateMode.ToString());
        if (force || !_aspectManuallyChanged) SelectByTag(AspectRatioComboBox, recommendation.AspectRatioMode.ToString());
        if (force)
        {
            _resolutionManuallyChanged = false;
            _fpsManuallyChanged = false;
            _aspectManuallyChanged = false;
        }
        _applyingRecommendations = false;
        UpdateEstimate();
        SaveUserSettings();
    }

    private void RestoreRecommended_Click(object sender, RoutedEventArgs e) => ApplyRecommendedSettings(force: true);

    private void Display_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_applyingRecommendations || _displays.Count == 0) return;
        RebuildResolutionItems();
        if (AutoRecommendCheckBox.IsChecked == true) ApplyRecommendedSettings(force: false);
        SaveUserSettings();
        UpdateEstimate();
    }

    private void AutoRecommend_Changed(object sender, RoutedEventArgs e)
    {
        if (_applyingRecommendations) return;
        if (AutoRecommendCheckBox.IsChecked == true) ApplyRecommendedSettings(force: true);
        SaveUserSettings();
    }

    private void CustomValue_Changed(object sender, TextChangedEventArgs e)
    {
        if (_applyingRecommendations) return;
        SaveUserSettings();
        UpdateEstimate();
    }

    private void PersistedCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        if (_applyingRecommendations) return;
        SaveUserSettings();
    }

    private void Language_Click(object sender, RoutedEventArgs e)
    {
        if (_cancellation is not null) return;
        var nextLanguage = LocalizationService.IsEnglish
            ? LocalizationService.Japanese
            : LocalizationService.English;
        LocalizationService.Apply(nextLanguage);
        _userSettings.Language = nextLanguage;

        RebuildResolutionItems();
        DisplayComboBox.Items.Refresh();
        if (_metadata is not null) MetadataTextBlock.Text = _metadata.ToDisplayString();
        ToolUpdateStatusTextBlock.Text = L("UpdateUnknown");
        ProgressTextBlock.Text = FindResource("IdleProgress").ToString() ?? L("IdleProgress");
        RefreshRecoverableJobs();
        UpdateEstimate();
        SaveUserSettings();
        AppendLog(L("LanguageChanged"));
    }

    private void UpdateCustomControlState()
    {
        if (CustomWidthTextBox is null) return;
        CustomWidthTextBox.IsEnabled = GetOutputResolution() == OutputResolutionMode.Custom && _cancellation is null;
        CustomHeightTextBox.IsEnabled = GetOutputResolution() == OutputResolutionMode.Custom && _cancellation is null;
        CustomFpsTextBox.IsEnabled = GetFpsMode() == FrameRateMode.Custom && _cancellation is null;
    }

    private void SaveUserSettings()
    {
        if (_applyingRecommendations || DisplayComboBox?.SelectedItem is not DisplayInfo display) return;
        try
        {
            _userSettings.SelectedDisplayId = display.Id;
            _userSettings.OutputResolution = GetOutputResolution();
            _userSettings.FrameRateMode = GetFpsMode();
            _userSettings.AspectRatioMode = GetAspectRatioMode();
            _userSettings.QualityPreset = GetQualityPreset();
            _userSettings.PerformancePreset = GetPerformancePreset();
            _userSettings.CustomWidth = ParseValueOrDefault(CustomWidthTextBox.Text, 1920);
            _userSettings.CustomHeight = ParseValueOrDefault(CustomHeightTextBox.Text, 1080);
            _userSettings.CustomFramesPerSecond = ParseDoubleOrDefault(CustomFpsTextBox.Text, 60);
            _userSettings.AutoApplyRecommendations = AutoRecommendCheckBox.IsChecked == true;
            _userSettings.ProtectSceneChanges = ProtectSceneChangesCheckBox.IsChecked == true;
            _userSettings.WorkspaceRootPath = WorkspaceStorageService.ResolveRoot(WorkspaceRootTextBox.Text);
            _userSettings.Language = LocalizationService.CurrentLanguage;
            _userSettingsService.Save(_userSettings);
        }
        catch { }
    }

    private VideoJobSettings BuildPlanningSettings()
    {
        var range = GetRangeSelection();
        return new VideoJobSettings
        {
            InputPath = InputPathTextBox?.Text ?? string.Empty,
            OutputPath = OutputPathTextBox?.Text ?? "output.mp4",
            ModelPreset = GetModelPreset(),
            QualityPreset = GetQualityPreset(),
            PerformancePreset = GetPerformancePreset(),
            OutputResolution = GetOutputResolution(),
            FrameRateMode = GetFpsMode(),
            AspectRatioMode = GetAspectRatioMode(),
            MonitorWidth = GetSelectedDisplay().PixelWidth,
            MonitorHeight = GetSelectedDisplay().PixelHeight,
            MonitorRefreshRate = GetSelectedDisplay().RefreshRate,
            CustomWidth = ParseValueOrDefault(CustomWidthTextBox.Text, 1920),
            CustomHeight = ParseValueOrDefault(CustomHeightTextBox.Text, 1080),
            CustomFramesPerSecond = ParseDoubleOrDefault(CustomFpsTextBox.Text, 60),
            ProtectSceneChanges = ProtectSceneChangesCheckBox?.IsChecked != false,
            WorkspaceRootPath = WorkspaceRootTextBox?.Text ?? string.Empty,
            RangeEnabled = range.Enabled,
            RangeStartSeconds = range.Start,
            RangeEndSeconds = range.End
        };
    }

    private (bool Enabled, double Start, double End) GetRangeSelection()
    {
        var maximum = Math.Max(0.1, _metadata?.DurationSeconds ?? RangeEndSlider?.Maximum ?? 1);
        if (RangeEnabledCheckBox?.IsChecked != true) return (false, 0, maximum);
        var start = VideoRangeService.TryParseTimecode(RangeStartTextBox?.Text, out var parsedStart)
            ? parsedStart : RangeStartSlider?.Value ?? 0;
        var end = VideoRangeService.TryParseTimecode(RangeEndTextBox?.Text, out var parsedEnd)
            ? parsedEnd : RangeEndSlider?.Value ?? maximum;
        return (true, start, end);
    }

    private void InitializeRangeControls(double durationSeconds)
    {
        _updatingRangeControls = true;
        var duration = Math.Max(0.1, durationSeconds);
        RangeStartSlider.Maximum = duration;
        RangeEndSlider.Maximum = duration;
        RangeStartSlider.Value = 0;
        RangeEndSlider.Value = duration;
        RangeStartTextBox.Text = VideoRangeService.FormatTimecode(0);
        RangeEndTextBox.Text = VideoRangeService.FormatTimecode(duration);
        RangeEnabledCheckBox.IsChecked = false;
        _updatingRangeControls = false;
        UpdateRangeControlState();
    }

    private void ApplyRangeSettings(VideoJobSettings settings)
    {
        _updatingRangeControls = true;
        var maximum = Math.Max(0.1, Math.Max(_metadata?.DurationSeconds ?? 0,
            Math.Max(settings.RangeEndSeconds, 1)));
        RangeStartSlider.Maximum = maximum;
        RangeEndSlider.Maximum = maximum;
        RangeStartSlider.Value = Math.Clamp(settings.RangeStartSeconds, 0, maximum);
        RangeEndSlider.Value = Math.Clamp(settings.RangeEndSeconds > 0 ? settings.RangeEndSeconds : maximum, 0, maximum);
        RangeStartTextBox.Text = VideoRangeService.FormatTimecode(RangeStartSlider.Value);
        RangeEndTextBox.Text = VideoRangeService.FormatTimecode(RangeEndSlider.Value);
        RangeEnabledCheckBox.IsChecked = settings.RangeEnabled;
        _updatingRangeControls = false;
        UpdateRangeControlState();
    }

    private void RangeEnabled_Changed(object sender, RoutedEventArgs e)
    {
        if (_updatingRangeControls) return;
        UpdateRangeControlState();
        UpdateEstimate();
    }

    private void RangeSlider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_updatingRangeControls || RangeStartSlider is null || RangeEndSlider is null) return;
        _updatingRangeControls = true;
        if (ReferenceEquals(sender, RangeStartSlider) && RangeStartSlider.Value >= RangeEndSlider.Value)
            RangeStartSlider.Value = Math.Max(0, RangeEndSlider.Value - 0.1);
        if (ReferenceEquals(sender, RangeEndSlider) && RangeEndSlider.Value <= RangeStartSlider.Value)
            RangeEndSlider.Value = Math.Min(RangeEndSlider.Maximum, RangeStartSlider.Value + 0.1);
        RangeStartTextBox.Text = VideoRangeService.FormatTimecode(RangeStartSlider.Value);
        RangeEndTextBox.Text = VideoRangeService.FormatTimecode(RangeEndSlider.Value);
        _updatingRangeControls = false;
        UpdateRangeSummary();
        UpdateEstimate();
    }

    private void RangeTime_LostFocus(object sender, RoutedEventArgs e)
    {
        if (_updatingRangeControls) return;
        if (!VideoRangeService.TryParseTimecode(RangeStartTextBox.Text, out var start) ||
            !VideoRangeService.TryParseTimecode(RangeEndTextBox.Text, out var end) ||
            start < 0 || end <= start || end > RangeEndSlider.Maximum + 0.05)
        {
            MessageBox.Show(this, L("RangeTimeInvalid"), L("SettingsCheckTitle"),
                MessageBoxButton.OK, MessageBoxImage.Warning);
            _updatingRangeControls = true;
            RangeStartTextBox.Text = VideoRangeService.FormatTimecode(RangeStartSlider.Value);
            RangeEndTextBox.Text = VideoRangeService.FormatTimecode(RangeEndSlider.Value);
            _updatingRangeControls = false;
            return;
        }
        _updatingRangeControls = true;
        RangeStartSlider.Value = start;
        RangeEndSlider.Value = end;
        RangeStartTextBox.Text = VideoRangeService.FormatTimecode(start);
        RangeEndTextBox.Text = VideoRangeService.FormatTimecode(end);
        _updatingRangeControls = false;
        UpdateRangeSummary();
        UpdateEstimate();
    }

    private void UpdateRangeControlState()
    {
        if (RangeEnabledCheckBox is null) return;
        var enabled = RangeEnabledCheckBox.IsChecked == true && _cancellation is null && _metadata is not null;
        RangeStartTextBox.IsEnabled = enabled;
        RangeEndTextBox.IsEnabled = enabled;
        RangeStartSlider.IsEnabled = enabled;
        RangeEndSlider.IsEnabled = enabled;
        RangeEnabledCheckBox.IsEnabled = _cancellation is null && _metadata is not null;
        UpdateRangeSummary();
    }

    private void UpdateRangeSummary()
    {
        if (RangeSummaryTextBlock is null) return;
        if (RangeEnabledCheckBox.IsChecked != true)
        {
            RangeSummaryTextBlock.Text = L("RangeFullVideo");
            return;
        }
        var duration = Math.Max(0, RangeEndSlider.Value - RangeStartSlider.Value);
        RangeSummaryTextBlock.Text = L("RangeDuration", VideoRangeService.FormatTimecode(duration));
    }

    private static void SelectByTag(ComboBox comboBox, string tag)
    {
        var matchingItem = comboBox.Items.OfType<ComboBoxItem>()
            .FirstOrDefault(x => string.Equals(x.Tag?.ToString(), tag, StringComparison.OrdinalIgnoreCase));
        if (matchingItem is not null) comboBox.SelectedItem = matchingItem;
    }

    private static int ParseValueOrDefault(string? value, int fallback)
        => int.TryParse(value, out var parsed) && parsed >= 2 ? parsed : fallback;

    private static double ParseDoubleOrDefault(string? value, double fallback)
        => double.TryParse(value, out var parsed) && parsed is >= 1 and <= 240 ? parsed : fallback;

    private static string FormatRemaining(TimeSpan value)
        => value.TotalHours >= 1
            ? $"{(int)value.TotalHours}:{value.Minutes:00}:{value.Seconds:00}"
            : $"{value.Minutes:00}:{value.Seconds:00}";

    private static string L(string key, params object?[] arguments)
        => LocalizationService.T(key, arguments);
}
