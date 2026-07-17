using System.Globalization;
using System.Windows;

namespace MagicRestorer.Services;

public static class LocalizationService
{
    public const string Japanese = "ja-JP";
    public const string English = "en-US";

    private static readonly IReadOnlyDictionary<string, string> JapaneseStrings = new Dictionary<string, string>
    {
        ["AppStarted"] = "Magic Restorer α v0.4.2 を起動しました。",
        ["HdrEnabled"] = "HDR有効", ["HdrSupported"] = "HDR対応", ["HdrUnknown"] = "HDR状態不明",
        ["MonitorDetected"] = "モニター検出: {0} / 使用可能領域 {1}×{2} / {3}",
        ["DropInstruction"] = "動画をドラッグ＆ドロップするか、［選択］を押してください。",
        ["InputDialogTitle"] = "処理する動画を選択", ["VideoFilter"] = "動画ファイル|*.mp4;*.mkv;*.mov;*.avi;*.webm;*.m4v|すべてのファイル|*.*",
        ["OutputDialogTitle"] = "出力動画の保存先", ["Mp4Filter"] = "MP4動画|*.mp4",
        ["WorkspaceDialogTitle"] = "中間PNGの一時保存フォルダを選択",
        ["VideoNotFound"] = "指定された動画が見つかりません。", ["Analyzing"] = "動画を解析しています...",
        ["InputLog"] = "入力: {0}", ["AnalysisCompleted"] = "解析完了: {0}", ["AnalysisCancelled"] = "動画解析をキャンセルしました。",
        ["AnalysisFailed"] = "解析に失敗しました。ツール配置とログを確認してください。", ["AnalysisError"] = "解析エラー: {0}",
        ["OverwriteQuestion"] = "出力ファイルが既に存在します。上書きしますか？", ["MissingToolsTitle"] = "必要なツールが不足しています",
        ["MissingToolsLog"] = "ツール不足: {0}", ["PreviewStarted"] = "10秒プレビューを開始します。", ["FullStarted"] = "全編処理を開始します。",
        ["CompletedProgress"] = "完了  100%", ["OutputCompleted"] = "出力完了: {0}", ["CompletedMessage"] = "処理が完了しました。",
        ["CancelledProgress"] = "キャンセル済み", ["CancelledLog"] = "処理をキャンセルしました。", ["ErrorProgress"] = "エラー",
        ["ErrorLog"] = "エラー: {0}", ["FailureMessage"] = "処理に失敗しました。ログと作業フォルダを確認してください。\n\n{0}",
        ["CancelRequested"] = "キャンセル要求を送信しました...", ["ToolCheckTitle"] = "ツール確認",
        ["NoRecoverableJob"] = "再開できる中断ジョブはありません。", ["RecoverySourceMissing"] = "元の入力動画が見つからないため再開できません。\n{0}",
        ["RecoveryDetail"] = "入力: {0}\n出力: {1}\n前回完了工程: {2}\n最終更新: {3}", ["PreviousStatus"] = "\n前回の状態: {0}",
        ["RecoveryQuestion"] = "{0}\n\nこのジョブを再開しますか？", ["RecoveryTitle"] = "中断ジョブから再開",
        ["ResumeJobCount"] = "中断ジョブを再開 ({0})", ["RecoverableCount"] = "再開可能な中断ジョブが{0}件あります。",
        ["ClosingQuestion"] = "動画処理中です。中断して終了しますか？\n完了済み工程は次回起動時に再利用できます。",
        ["UpdateUnknown"] = "更新: 未確認", ["UpdateChecking"] = "更新: 確認中...", ["UpdateAvailable"] = "更新あり: {0}件", ["UpdateErrors"] = "更新: {0}件を確認できません",
        ["UpdateLatest"] = "更新: すべて最新版", ["Unknown"] = "不明", ["Unavailable"] = "確認不可",
        ["UpdateLog"] = "更新確認 [{0}]: 搭載 {1} / 公開 {2} / {3} / {4}",
        ["UpdateItem"] = "{0}\n搭載版: {1}\n公開最新版: {2}\n{3}\n公式: {4}",
        ["UpdateFooter"] = "\n\n更新は通知のみです。互換性確認前の自動ダウンロード・自動置換は行いません。",
        ["UpdateTitle"] = "搭載ツール更新確認", ["UpdateTimeout"] = "更新: タイムアウト",
        ["UpdateTimeoutLog"] = "搭載ツールの更新確認がタイムアウトしました。動画処理には影響ありません。",
        ["UpdateFailed"] = "更新: 確認失敗", ["UpdateFailedLog"] = "搭載ツールの更新確認に失敗しました: {0}",
        ["OutputFolderMissing"] = "出力フォルダがまだ存在しません。", ["AlreadyRunning"] = "別の処理が実行中です。",
        ["SelectInput"] = "入力動画を選択してください。", ["OutputRequired"] = "出力先を指定してください。",
        ["WorkspaceRequired"] = "中間PNGの一時保存先を指定してください。", ["WorkspaceVerified"] = "一時保存先を確認しました: {0} / 空き {1:0.0} GiB",
        ["SettingsCheckTitle"] = "設定を確認してください", ["TuningRange"] = "{0}は{1}～{2}の整数で指定してください。",
        ["GpuNumber"] = "GPU番号", ["TileSize"] = "タイルサイズ", ["LoadThreads"] = "loadスレッド数", ["ProcessThreads"] = "procスレッド数", ["SaveThreads"] = "saveスレッド数",
        ["EstimateHighResolution"] = " 高解像度入力では4K指定を推奨します。",
        ["Estimate"] = "入力: {0}×{1} / {2:0.###}fps → 出力: {3}×{4} / {5:0.###}fps\n画素数 {6:0.00}倍 / フレーム数 {7:0.00}倍 / 推定処理時間 約{8:0.#}～{9:0.#}分 / 推定作業容量 約{10:0.#}GB\nモデル: {11} / 品質: {12} / 速度: {13} / 補間: {14} / {15} / {16}{17}",
        ["None"] = "なし", ["WarningPrefix"] = "\n⚠ {0}", ["FallbackMonitor"] = "メインモニター（取得不可）",
        ["MonitorResolution"] = "{0}×{1}（モニターに合わせる・推奨）", ["Resolution4K"] = "3840×2160（4K）",
        ["SameAsSource"] = "元動画と同じ", ["Custom"] = "カスタム", ["LanguageChanged"] = "表示言語を日本語に変更しました。",
        ["PrimarySuffix"] = "（メイン）", ["HdrEnabledSuffix"] = " / HDR有効", ["HdrSupportedSuffix"] = " / HDR対応",
        ["Interlaced"] = "インターレース ({0})", ["Progressive"] = "プログレッシブ",
        ["VideoMetadata"] = "{0}×{1} / {2:0.###} fps / {3:hh\\:mm\\:ss} / 約{4:N0}フレーム / {5}",
        ["RecommendUpscale"] = "入力がモニターより小さいため、{0}×{1}までのアップスケールを推奨します。",
        ["RecommendRestore"] = "入力とモニターが同じ解像度のため、解像度維持と復元処理を推奨します。",
        ["RecommendDownscale"] = "入力がモニターより大きいため、モニターに合わせた高品質縮小を推奨します。",
        ["RecommendKeepFps"] = "入力が60fps以上のため、元動画と同じFPSを推奨します。",
        ["Recommend120"] = "ゲーム映像かつ120Hz以上のモニターのため、120fpsを推奨候補にします。",
        ["Recommend60"] = "一般動画として60fpsを推奨します。",
        ["MonitorExceeded"] = "選択した解像度は現在のモニター解像度を超えています。処理時間と出力容量が増えますが、現在のモニター上では差が分かりにくい可能性があります。",
        ["Fps120Warning"] = "120fps出力は中間フレーム生成により処理時間と作業容量が大幅に増えます。",
        ["AdviceUpscale"] = "モニター解像度までアップスケール", ["AdviceRestore"] = "解像度を維持して復元処理",
        ["AdviceDownscale"] = "モニター解像度へ高品質縮小", ["AdviceKeepResolution"] = "元解像度維持",
        ["AdviceInterpolate"] = "RIFEで実フレームを生成して{0:0.###}fps化", ["AdviceReduceFps"] = "FFmpegで高品質にフレームレート調整", ["AdviceKeepFps"] = "元FPSを維持",
        ["FfmpegMissing"] = "FFmpegが見つかりません。tools/ffmpeg/bin/ffmpeg.exeへ配置してください。詳しくはFFMPEG_SETUP.txtを確認してください。",
        ["FfprobeMissing"] = "FFprobeが見つかりません。tools/ffmpeg/bin/ffprobe.exeへ配置してください。詳しくはFFMPEG_SETUP.txtを確認してください。",
        ["RealEsrganMissing"] = "Real-ESRGANが見つかりません。tools/realesrganへ配置してください。",
        ["RifeMissing"] = "RIFEが見つかりません。tools/rifeへ配置してください。", ["NotDetected"] = "未検出",
        ["FfmpegReleaseUnknown"] = "公式リリース一覧から最新版を判定できませんでした。",
        ["InstalledVersionUnknown"] = "インストール済みバージョンを判定できないため、更新の要否は不明です。",
        ["StableUpdateAvailable"] = "新しい安定版があります。Magic Restorerでの互換性確認前は置き換えません。",
        ["StableCurrent"] = "公式安定版と同等または新しい版です。", ["UpdateConnectFailed"] = "更新確認に接続できませんでした。",
        ["ReleaseTagFailed"] = "公式リリースのタグを取得できませんでした。", ["ReleaseAvailable"] = "新しい公開版があります。互換性未確認のため自動更新しません。",
        ["LatestRelease"] = "最新版です。", ["ReleaseParseFailed"] = "更新確認に接続できないか、応答を解析できませんでした。",
        ["WorkspaceDriveUnknown"] = "一時保存先のドライブを判定できません。", ["WorkspaceRootRejected"] = "ドライブ直下ではなく、専用フォルダを指定してください。",
        ["ProcessStartFailed"] = "プロセスを開始できませんでした: {0}", ["CommandFailed"] = "コマンドが失敗しました。終了コード: {0}\n{1}",
        ["SettingsFolderUnknown"] = "設定保存フォルダを決定できません。", ["FfprobeNotFound"] = "ffprobe.exeが見つかりません。",
        ["NoVideoStream"] = "入力ファイルに映像ストリームがありません。", ["FpsUnavailable"] = "フレームレートを取得できませんでした。",
        ["SelectedMonitor"] = "選択モニター", ["InvalidResumeWorkspace"] = "再開用作業フォルダが無効か、Magic Restorerの管理外です。",
        ["WorkspaceLog"] = "作業フォルダ: {0}", ["TempRootLog"] = "一時保存先: {0} / 空き {1:0.0} GiB",
        ["RawEstimateLog"] = "一時作業容量の非圧縮上限目安: {0:0.0} GiB（実際の可逆PNGは内容により小さくなります）",
        ["LowSpaceWarning"] = "警告: 一時保存先の空き容量が非圧縮上限目安を下回ります。処理中の空き容量を確認してください。",
        ["ResumeStageLog"] = "中断ジョブを再開します。前回完了工程: {0}", ["InputMetadataLog"] = "入力メタデータ: {0}",
        ["OutputResolutionLog"] = "出力解像度: {0}×{1} / AI処理倍率: {2}倍", ["OutputFpsLog"] = "出力FPS: {0:0.###} / 画素数比: {1:0.00}倍 / フレーム数比: {2:0.00}倍",
        ["AspectLog"] = "アスペクト比処理: {0} / FFmpegフィルター: {1}", ["WarningLog"] = "警告: {0}",
        ["IntermediateFormatLog"] = "中間形式: RGB24 PNG（入力展開は速度優先圧縮、AI出力は可逆PNG）",
        ["RealSettingsLog"] = "Real-ESRGAN設定: GPU={0}, tile={1}, threads={2}:{3}:{4}", ["PresetsLog"] = "プリセット: 品質={0} / 処理速度={1}",
        ["StorageDetectedLog"] = "作業ストレージ判定: {0} / {1} / {2} / {3}", ["HddWarning"] = "警告: 作業フォルダがSSDと判定されませんでした。大量の中間PNGによりAI処理が待機する可能性があります。",
        ["StorageUnknown"] = "作業ストレージのSSD/HDD判定を取得できませんでした。", ["ResumeExtract"] = "再開: 完了済みのフレーム展開を再利用します（{0:N0}枚）。",
        ["StageExtract"] = "フレーム展開", ["ExtractMessage"] = "入力動画をPNGフレームへ展開します。", ["FramesMissing"] = "展開されたフレームが不足しています。",
        ["StageCompletedFrames"] = "工程完了 [{0}]: {1} / {2:N0}枚 / {3:0.000} fps / {4:0.0} ms/枚",
        ["ResumeUpscale"] = "再開: 完了済みのAIアップスケールを再利用します（{0:N0}枚）。", ["StageUpscale"] = "AIアップスケール", ["UpscaleMessage"] = "Real-ESRGANを開始します。",
        ["ResumeInterpolation"] = "再開: 完了済みのフレーム補間を再利用します（{0:N0}枚）。", ["StagePreResize"] = "補間前リサイズ",
        ["PreResizeMessage"] = "RIFE入力を{0}×{1}へ高品質縮小します。", ["PreResizeOptimization"] = "高速化: RIFE前に{0}×{1}へ変換します（最終エンコード時の二重リサイズなし）。",
        ["StageInterpolation"] = "フレーム補間", ["InterpolationMessage"] = "RIFEで{0:N0}フレームを生成します。",
        ["SceneProtectionLog"] = "場面転換保護: {0:N0}箇所を検出 / 補間フレーム {1:N0}枚を安全な隣接フレームへ置換",
        ["StageEncoding"] = "動画再構成", ["EncodingMessage"] = "映像と音声をMP4へ再構成します。", ["EncodingComplete"] = "工程完了 [動画再構成]: {0}",
        ["OutputMissing"] = "出力ファイルが作成されませんでした。", ["StageComplete"] = "完了", ["ProcessingComplete"] = "処理が完了しました。", ["OutputLog"] = "出力: {0}",
        ["LogArchivePath"] = "完了ログ保存先: {0}", ["DeleteWorkspace"] = "成功した作業フォルダを削除します。",
        ["ArchiveFailedKeep"] = "警告: 完了ログを退避できなかったため、診断用の作業フォルダを残します。",
        ["InterruptedReason"] = "ユーザー操作またはアプリ終了により中断されました。", ["InterruptedLog"] = "処理を中断しました。完了済み工程は次回の再開に利用できます。",
        ["KeepDiagnostic"] = "診断用に作業フォルダを残します。", ["ProcessingFailedLog"] = "処理失敗: {0}",
        ["FfmpegExtractStage"] = "FFmpegによるフレーム展開", ["SceneDetected"] = "場面転換検出: {0:N0}箇所（しきい値12%）",
        ["HighestTtaLog"] = "最高品質: Real-ESRGANのTTA（test-time augmentation）を有効にします。処理時間は大幅に増加します。",
        ["RealCommand"] = "Real-ESRGANコマンド: {0}", ["UpscaledFramesMissing"] = "アップスケール済みフレームが不足しています。{0}/{1}",
        ["RifeCommand"] = "RIFEコマンド: {0}", ["RifeOutputMissing"] = "RIFEの出力フレームが作成されませんでした。",
        ["ResizeCommand"] = "補間前リサイズコマンド: {0}", ["FfmpegResizeStage"] = "FFmpegによる補間前リサイズ",
        ["ResizeFramesMissing"] = "補間前リサイズのフレームが不足しています。{0}/{1}", ["ResizeComplete"] = "工程完了 [補間前リサイズ]: {0} / {1:N0}枚 / {2:0.000} fps",
        ["OutputFolderUnknown"] = "出力フォルダを決定できません。", ["EncoderSelected"] = "選択されたエンコーダー: {0}",
        ["StreamsPreserved"] = "入力ストリーム保持: 音声 {0}本 / テキスト字幕 {1}本 / チャプター {2}件",
        ["ExcludeSubtitles"] = "警告: MP4へ安全に変換できない画像字幕を除外します: {0}", ["FfmpegEncodeStage"] = "FFmpegによる動画再構成",
        ["FrameProgress"] = "{0}: {1:N0}/{2:N0} フレーム", ["GpuIdleWarning"] = "警告: GPU使用率が1分以上10%未満です。画像I/O、他プロセス、タイル設定を確認してください。",
        ["StageMeasurement"] = "工程計測 [{0}]: {1:N0}/{2:N0}, {3:0.000} fps, GPU {4}%, VRAM {5}/{6} MiB, {7:0.0} W",
        ["CpuAverage"] = "CPU平均 {0:0.0}%", ["PeakRam"] = " / Peak RAM {0:0} MiB", ["GpuNotMeasured"] = "GPU計測なし",
        ["StageStats"] = "工程完了 [{0}]: {1} / {2:N0}枚 / {3:0.000} fps / {4:0.0} ms/枚 / {5} / {6}",
        ["GpuStats"] = "GPU平均 {0:0.0}% / 最大VRAM {1} MiB", ["WorkspaceDriveLog"] = "作業ドライブ: {0} / {1} / 空き {2:0.0} GiB。SSD/HDD判定は診断ログで別途確認します。",
        ["DriveInfoFailed"] = "作業ドライブ情報を取得できませんでした: {0}", ["RifeModelMissing"] = "RIFEモデル（rife-v4.6 または rife-v4）が見つかりません。",
        ["LogSaved"] = "完了ログを保存しました: {0}", ["LogSaveFailed"] = "完了ログの保存に失敗しました: {0}",
        ["StageFailed"] = "{0}が失敗しました。終了コード: {1}\n{2}", ["InputVideoMissing"] = "入力動画が見つかりません。",
        ["OutputSameAsInput"] = "入力動画と同じパスへ上書き出力することはできません。", ["Mp4Only"] = "v0.1の出力形式はMP4です。",
        ["TileRangeError"] = "タイルサイズは0（自動）または32～4096です。", ["ThreadRangeError"] = "Real-ESRGANスレッド数は1～16です。",
        ["DeleteWorkspaceFailed"] = "作業フォルダの削除に失敗しました: {0}"
    };

    private static readonly IReadOnlyDictionary<string, string> EnglishStrings = new Dictionary<string, string>
    {
        ["AppStarted"] = "Magic Restorer α v0.4.2 started.",
        ["HdrEnabled"] = "HDR enabled", ["HdrSupported"] = "HDR supported", ["HdrUnknown"] = "HDR status unknown",
        ["MonitorDetected"] = "Monitor detected: {0} / work area {1}×{2} / {3}",
        ["DropInstruction"] = "Drag and drop a video, or click Browse.",
        ["InputDialogTitle"] = "Select a video to process", ["VideoFilter"] = "Video files|*.mp4;*.mkv;*.mov;*.avi;*.webm;*.m4v|All files|*.*",
        ["OutputDialogTitle"] = "Select the output video", ["Mp4Filter"] = "MP4 video|*.mp4",
        ["WorkspaceDialogTitle"] = "Select a folder for temporary PNG files",
        ["VideoNotFound"] = "The specified video was not found.", ["Analyzing"] = "Analyzing video...",
        ["InputLog"] = "Input: {0}", ["AnalysisCompleted"] = "Analysis complete: {0}", ["AnalysisCancelled"] = "Video analysis was cancelled.",
        ["AnalysisFailed"] = "Analysis failed. Check the tool installation and log.", ["AnalysisError"] = "Analysis error: {0}",
        ["OverwriteQuestion"] = "The output file already exists. Overwrite it?", ["MissingToolsTitle"] = "Required tools are missing",
        ["MissingToolsLog"] = "Missing tools: {0}", ["PreviewStarted"] = "Starting 10-second preview.", ["FullStarted"] = "Starting full video processing.",
        ["CompletedProgress"] = "Complete  100%", ["OutputCompleted"] = "Output complete: {0}", ["CompletedMessage"] = "Processing is complete.",
        ["CancelledProgress"] = "Cancelled", ["CancelledLog"] = "Processing was cancelled.", ["ErrorProgress"] = "Error",
        ["ErrorLog"] = "Error: {0}", ["FailureMessage"] = "Processing failed. Check the log and working folder.\n\n{0}",
        ["CancelRequested"] = "Cancellation requested...", ["ToolCheckTitle"] = "Tool check",
        ["NoRecoverableJob"] = "There are no interrupted jobs that can be resumed.", ["RecoverySourceMissing"] = "The original input video could not be found.\n{0}",
        ["RecoveryDetail"] = "Input: {0}\nOutput: {1}\nLast completed stage: {2}\nLast updated: {3}", ["PreviousStatus"] = "\nPrevious status: {0}",
        ["RecoveryQuestion"] = "{0}\n\nResume this job?", ["RecoveryTitle"] = "Resume interrupted job",
        ["ResumeJobCount"] = "Resume interrupted job ({0})", ["RecoverableCount"] = "{0} interrupted job(s) can be resumed.",
        ["ClosingQuestion"] = "Video processing is in progress. Cancel it and exit?\nCompleted stages can be reused the next time the app starts.",
        ["UpdateUnknown"] = "Updates: not checked", ["UpdateChecking"] = "Updates: checking...", ["UpdateAvailable"] = "Updates available: {0}", ["UpdateErrors"] = "Updates: unable to check {0}",
        ["UpdateLatest"] = "Updates: all tools are current", ["Unknown"] = "unknown", ["Unavailable"] = "unavailable",
        ["UpdateLog"] = "Update check [{0}]: installed {1} / published {2} / {3} / {4}",
        ["UpdateItem"] = "{0}\nInstalled: {1}\nLatest published: {2}\n{3}\nOfficial source: {4}",
        ["UpdateFooter"] = "\n\nUpdates are notifications only. Tools are not downloaded or replaced before compatibility testing.",
        ["UpdateTitle"] = "Bundled tool updates", ["UpdateTimeout"] = "Updates: timed out",
        ["UpdateTimeoutLog"] = "The tool update check timed out. Video processing is not affected.",
        ["UpdateFailed"] = "Updates: check failed", ["UpdateFailedLog"] = "The tool update check failed: {0}",
        ["OutputFolderMissing"] = "The output folder does not exist yet.", ["AlreadyRunning"] = "Another process is already running.",
        ["SelectInput"] = "Select an input video.", ["OutputRequired"] = "Specify an output path.",
        ["WorkspaceRequired"] = "Specify a temporary PNG folder.", ["WorkspaceVerified"] = "Temporary folder verified: {0} / {1:0.0} GiB free",
        ["SettingsCheckTitle"] = "Check settings", ["TuningRange"] = "{0} must be an integer from {1} to {2}.",
        ["GpuNumber"] = "GPU number", ["TileSize"] = "tile size", ["LoadThreads"] = "load thread count", ["ProcessThreads"] = "process thread count", ["SaveThreads"] = "save thread count",
        ["EstimateHighResolution"] = " 4K output is recommended for high-resolution input.",
        ["Estimate"] = "Input: {0}×{1} / {2:0.###} fps → Output: {3}×{4} / {5:0.###} fps\nPixels {6:0.00}× / frames {7:0.00}× / estimated time {8:0.#}–{9:0.#} min / estimated temporary storage {10:0.#} GB\nModel: {11} / quality: {12} / speed: {13} / interpolation: {14} / {15} / {16}{17}",
        ["None"] = "none", ["WarningPrefix"] = "\n⚠ {0}", ["FallbackMonitor"] = "Primary monitor (unavailable)",
        ["MonitorResolution"] = "{0}×{1} (match monitor, recommended)", ["Resolution4K"] = "3840×2160 (4K)",
        ["SameAsSource"] = "Same as source", ["Custom"] = "Custom", ["LanguageChanged"] = "Display language changed to English.",
        ["PrimarySuffix"] = " (primary)", ["HdrEnabledSuffix"] = " / HDR enabled", ["HdrSupportedSuffix"] = " / HDR supported",
        ["Interlaced"] = "interlaced ({0})", ["Progressive"] = "progressive",
        ["VideoMetadata"] = "{0}×{1} / {2:0.###} fps / {3:hh\\:mm\\:ss} / approx. {4:N0} frames / {5}",
        ["RecommendUpscale"] = "The input is smaller than the monitor. Upscaling to {0}×{1} is recommended.",
        ["RecommendRestore"] = "The input matches the monitor resolution. Keeping the resolution and applying restoration is recommended.",
        ["RecommendDownscale"] = "The input is larger than the monitor. High-quality downscaling to the monitor is recommended.",
        ["RecommendKeepFps"] = "The input is already 60 fps or higher. Keeping the source frame rate is recommended.",
        ["Recommend120"] = "120 fps is a recommended option for game footage on a 120 Hz or faster monitor.",
        ["Recommend60"] = "60 fps is recommended for general video.",
        ["MonitorExceeded"] = "The selected resolution exceeds the current monitor resolution. Processing time and output size will increase, but the difference may be difficult to see on this monitor.",
        ["Fps120Warning"] = "120 fps output greatly increases processing time and temporary storage because intermediate frames must be generated.",
        ["AdviceUpscale"] = "Upscale to the monitor resolution", ["AdviceRestore"] = "Keep resolution and restore detail",
        ["AdviceDownscale"] = "High-quality downscale to the monitor", ["AdviceKeepResolution"] = "Keep source resolution",
        ["AdviceInterpolate"] = "Generate real intermediate frames with RIFE for {0:0.###} fps", ["AdviceReduceFps"] = "Adjust frame rate with high-quality FFmpeg processing", ["AdviceKeepFps"] = "Keep source frame rate",
        ["FfmpegMissing"] = "FFmpeg was not found. Place it at tools/ffmpeg/bin/ffmpeg.exe. See FFMPEG_SETUP.txt for details.",
        ["FfprobeMissing"] = "FFprobe was not found. Place it at tools/ffmpeg/bin/ffprobe.exe. See FFMPEG_SETUP.txt for details.",
        ["RealEsrganMissing"] = "Real-ESRGAN was not found. Place it under tools/realesrgan.",
        ["RifeMissing"] = "RIFE was not found. Place it under tools/rife.", ["NotDetected"] = "not detected",
        ["FfmpegReleaseUnknown"] = "The latest version could not be determined from the official release list.",
        ["InstalledVersionUnknown"] = "The installed version could not be determined, so update status is unknown.",
        ["StableUpdateAvailable"] = "A newer stable release is available. It will not be replaced before Magic Restorer compatibility testing.",
        ["StableCurrent"] = "This version is equivalent to or newer than the official stable release.", ["UpdateConnectFailed"] = "Could not connect for the update check.",
        ["ReleaseTagFailed"] = "Could not retrieve the official release tag.", ["ReleaseAvailable"] = "A newer release is available. Automatic updating is disabled until compatibility is tested.",
        ["LatestRelease"] = "This is the latest release.", ["ReleaseParseFailed"] = "Could not connect for the update check or parse the response.",
        ["WorkspaceDriveUnknown"] = "The drive for the temporary folder could not be determined.", ["WorkspaceRootRejected"] = "Choose a dedicated folder, not the root of a drive.",
        ["ProcessStartFailed"] = "Could not start process: {0}", ["CommandFailed"] = "Command failed with exit code {0}.\n{1}",
        ["SettingsFolderUnknown"] = "The settings folder could not be determined.", ["FfprobeNotFound"] = "ffprobe.exe was not found.",
        ["NoVideoStream"] = "The input file contains no video stream.", ["FpsUnavailable"] = "The frame rate could not be read.",
        ["SelectedMonitor"] = "Selected monitor", ["InvalidResumeWorkspace"] = "The resume workspace is invalid or is not managed by Magic Restorer.",
        ["WorkspaceLog"] = "Working folder: {0}", ["TempRootLog"] = "Temporary storage: {0} / {1:0.0} GiB free",
        ["RawEstimateLog"] = "Estimated uncompressed temporary storage limit: {0:0.0} GiB (actual lossless PNG size depends on content)",
        ["LowSpaceWarning"] = "Warning: free temporary storage is below the uncompressed estimate. Monitor free space during processing.",
        ["ResumeStageLog"] = "Resuming interrupted job. Last completed stage: {0}", ["InputMetadataLog"] = "Input metadata: {0}",
        ["OutputResolutionLog"] = "Output resolution: {0}×{1} / AI scale: {2}×", ["OutputFpsLog"] = "Output fps: {0:0.###} / pixel ratio: {1:0.00}× / frame ratio: {2:0.00}×",
        ["AspectLog"] = "Aspect handling: {0} / FFmpeg filter: {1}", ["WarningLog"] = "Warning: {0}",
        ["IntermediateFormatLog"] = "Intermediate format: RGB24 PNG (fast compression for extracted input, lossless AI output)",
        ["RealSettingsLog"] = "Real-ESRGAN settings: GPU={0}, tile={1}, threads={2}:{3}:{4}", ["PresetsLog"] = "Presets: quality={0} / speed={1}",
        ["StorageDetectedLog"] = "Working storage: {0} / {1} / {2} / {3}", ["HddWarning"] = "Warning: the working folder was not detected as an SSD. Heavy intermediate PNG I/O may make AI processing wait.",
        ["StorageUnknown"] = "SSD/HDD status could not be detected for the working storage.", ["ResumeExtract"] = "Resume: reusing completed frame extraction ({0:N0} frames).",
        ["StageExtract"] = "Frame extraction", ["ExtractMessage"] = "Extracting the input video to PNG frames.", ["FramesMissing"] = "Too few extracted frames were created.",
        ["StageCompletedFrames"] = "Stage complete [{0}]: {1} / {2:N0} frames / {3:0.000} fps / {4:0.0} ms/frame",
        ["ResumeUpscale"] = "Resume: reusing completed AI upscaling ({0:N0} frames).", ["StageUpscale"] = "AI upscaling", ["UpscaleMessage"] = "Starting Real-ESRGAN.",
        ["ResumeInterpolation"] = "Resume: reusing completed frame interpolation ({0:N0} frames).", ["StagePreResize"] = "Pre-interpolation resize",
        ["PreResizeMessage"] = "High-quality downscaling RIFE input to {0}×{1}.", ["PreResizeOptimization"] = "Fast mode: resizing to {0}×{1} before RIFE (no duplicate resize during final encoding).",
        ["StageInterpolation"] = "Frame interpolation", ["InterpolationMessage"] = "Generating {0:N0} frames with RIFE.",
        ["SceneProtectionLog"] = "Scene-cut protection: {0:N0} cuts detected / replaced {1:N0} interpolated frames with safe neighboring frames",
        ["StageEncoding"] = "Video reconstruction", ["EncodingMessage"] = "Reconstructing video and audio as MP4.", ["EncodingComplete"] = "Stage complete [Video reconstruction]: {0}",
        ["OutputMissing"] = "The output file was not created.", ["StageComplete"] = "Complete", ["ProcessingComplete"] = "Processing is complete.", ["OutputLog"] = "Output: {0}",
        ["LogArchivePath"] = "Completed log archive: {0}", ["DeleteWorkspace"] = "Deleting the successful job's working folder.",
        ["ArchiveFailedKeep"] = "Warning: the completed log could not be archived, so the diagnostic working folder will be kept.",
        ["InterruptedReason"] = "Interrupted by the user or application exit.", ["InterruptedLog"] = "Processing was interrupted. Completed stages can be reused when resuming.",
        ["KeepDiagnostic"] = "Keeping the working folder for diagnostics.", ["ProcessingFailedLog"] = "Processing failed: {0}",
        ["FfmpegExtractStage"] = "FFmpeg frame extraction", ["SceneDetected"] = "Scene-cut detection: {0:N0} cut(s) (12% threshold)",
        ["HighestTtaLog"] = "Highest quality: enabling Real-ESRGAN test-time augmentation (TTA). Processing time will increase substantially.",
        ["RealCommand"] = "Real-ESRGAN command: {0}", ["UpscaledFramesMissing"] = "Upscaled frames are missing. {0}/{1}",
        ["RifeCommand"] = "RIFE command: {0}", ["RifeOutputMissing"] = "RIFE did not create output frames.",
        ["ResizeCommand"] = "Pre-interpolation resize command: {0}", ["FfmpegResizeStage"] = "FFmpeg pre-interpolation resize",
        ["ResizeFramesMissing"] = "Pre-interpolation resized frames are missing. {0}/{1}", ["ResizeComplete"] = "Stage complete [Pre-interpolation resize]: {0} / {1:N0} frames / {2:0.000} fps",
        ["OutputFolderUnknown"] = "The output folder could not be determined.", ["EncoderSelected"] = "Selected encoder: {0}",
        ["StreamsPreserved"] = "Preserving input streams: {0} audio / {1} text subtitle / {2} chapter(s)",
        ["ExcludeSubtitles"] = "Warning: excluding image subtitles that cannot be safely converted to MP4: {0}", ["FfmpegEncodeStage"] = "FFmpeg video reconstruction",
        ["FrameProgress"] = "{0}: {1:N0}/{2:N0} frames", ["GpuIdleWarning"] = "Warning: GPU utilization stayed below 10% for over one minute. Check image I/O, other processes, and tile settings.",
        ["StageMeasurement"] = "Stage measurement [{0}]: {1:N0}/{2:N0}, {3:0.000} fps, GPU {4}%, VRAM {5}/{6} MiB, {7:0.0} W",
        ["CpuAverage"] = "CPU average {0:0.0}%", ["PeakRam"] = " / peak RAM {0:0} MiB", ["GpuNotMeasured"] = "GPU not measured",
        ["StageStats"] = "Stage complete [{0}]: {1} / {2:N0} frames / {3:0.000} fps / {4:0.0} ms/frame / {5} / {6}",
        ["GpuStats"] = "GPU average {0:0.0}% / max VRAM {1} MiB", ["WorkspaceDriveLog"] = "Working drive: {0} / {1} / {2:0.0} GiB free. SSD/HDD detection is reported separately.",
        ["DriveInfoFailed"] = "Could not read working drive information: {0}", ["RifeModelMissing"] = "RIFE model rife-v4.6 or rife-v4 was not found.",
        ["LogSaved"] = "Completed log saved: {0}", ["LogSaveFailed"] = "Could not save the completed log: {0}",
        ["StageFailed"] = "{0} failed with exit code {1}.\n{2}", ["InputVideoMissing"] = "The input video was not found.",
        ["OutputSameAsInput"] = "The output cannot overwrite the input video at the same path.", ["Mp4Only"] = "The v0.1 output format is MP4.",
        ["TileRangeError"] = "Tile size must be 0 (automatic) or 32–4096.", ["ThreadRangeError"] = "Real-ESRGAN thread counts must be 1–16.",
        ["DeleteWorkspaceFailed"] = "Could not delete the working folder: {0}"
    };

    public static string CurrentLanguage { get; private set; } = Japanese;
    public static bool IsEnglish => CurrentLanguage == English;

    public static string Normalize(string? language)
        => string.Equals(language, English, StringComparison.OrdinalIgnoreCase) ? English : Japanese;

    public static void Apply(string? language)
    {
        CurrentLanguage = Normalize(language);
        var culture = CultureInfo.GetCultureInfo(CurrentLanguage);
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;

        var resources = Application.Current?.Resources;
        if (resources is null) return;
        var old = resources.MergedDictionaries
            .Where(dictionary => dictionary.Source?.OriginalString.Contains("Resources/Strings.", StringComparison.OrdinalIgnoreCase) == true)
            .ToArray();
        foreach (var dictionary in old) resources.MergedDictionaries.Remove(dictionary);
        var suffix = IsEnglish ? "en" : "ja";
        resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri($"Resources/Strings.{suffix}.xaml", UriKind.Relative)
        });
    }

    public static string T(string key, params object?[] arguments)
    {
        var dictionary = IsEnglish ? EnglishStrings : JapaneseStrings;
        var template = dictionary.TryGetValue(key, out var value) ? value : key;
        return arguments.Length == 0 ? template : string.Format(CultureInfo.CurrentCulture, template, arguments);
    }
}
