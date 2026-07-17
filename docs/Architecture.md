# Architecture

## 構成

```text
MagicRestorer.App (WPF)
  MainWindow
    ├─ 入出力選択
    ├─ 設定
    ├─ 進捗・ログ
    └─ キャンセル

Services
  ToolLocator          外部ツール探索
  ProcessRunner        外部プロセス実行・停止
  VideoProbeService    FFprobe JSON解析
  PipelineService      動画処理オーケストレーション
  EncoderDetector      FFmpegエンコーダー検出

Models
  VideoMetadata
  VideoJobSettings
  PipelineProgress
  ToolPaths
```

## 作業ディレクトリ

```text
%LOCALAPPDATA%/MagicRestorer/Jobs/{timestamp}_{guid}/
  input_frames/
  upscaled_frames/
  interpolated_frames/
  magic-restorer.log
```

成功時は設定に応じて削除します。失敗時は診断のため残します。

## フレーム番号

FFmpeg、Real-ESRGAN、RIFEで共通して8桁の連番PNGを使用します。

```text
00000000.png
00000001.png
...
```

## FPS

- `avg_frame_rate`を優先し、無効な場合は`r_frame_rate`を利用する。
- 2倍補間時は入力FPS×2で再構成する。
- VFR入力はv0.1でCFRへ正規化する。

## セキュリティ

- シェルを介さず、ArgumentListで引数を渡す。
- 入力ファイルは読み取りのみ。
- 出力先の既存ファイルはUIで確認後に上書きする。
- ログへ個人情報を積極的に収集しない。
