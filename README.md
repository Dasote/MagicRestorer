# Magic Restorer α v0.4.4

[English](README.en.md)

Magic Restorerは、AI動画アップスケールとフレーム補間をWindows PC内で実行するオープンソースのデスクトップアプリです。動画や中間フレームをクラウドへ送信せず、Real-ESRGAN ncnn Vulkan、RIFE ncnn Vulkan、FFmpegを別プロセスとして使用します。

> α版です。重要な元動画は必ず別に保管し、短いプレビューで設定を確認してから全編処理してください。

## 主な機能

- MP4 / MKV / MOV / AVI / WebMの選択とドラッグ＆ドロップ
- 開始・終了時刻またはスライダーで指定した範囲だけを切り出してAI処理
- Real-ESRGANによる実写・アニメ向け2倍／4倍アップスケール
- RIFEによる実中間フレーム生成と60 / 90 / 120fps出力
- 接続モニターに合わせた解像度・FPS推奨
- アスペクト比維持、黒帯、中央クロップ
- 標準／高／最高の画質プリセットと、標準／高速／最大負荷の性能プリセット
- 場面転換をまたぐ補間の保護
- 複数音声、テキスト字幕、チャプターの保持
- 完成済みフレームを再利用する中断ジョブ再開、完成時だけの進捗通知、実測履歴による時間予測補正
- 中断ジョブの使用容量確認と、元動画・出力動画を保護した安全な削除
- 処理履歴から出力・ログ・作業フォルダを開く機能と、完了済み中間ファイルの安全な整理
- 中間PNGの一時保存先指定
- 日本語／英語の即時切り替えと設定保存
- 搭載ツールの公式更新確認（通知のみ、自動置換なし）

## 動作環境

- Windows 10 / 11 64bit
- Vulkan対応GPUと対応ドライバー
- 十分な空き容量のある一時保存先
- FFmpegとFFprobe

公開用インストーラーとPortable版は.NETを自己完結で含むため、.NET Desktop Runtimeを別途導入する必要はありません。

## FFmpegについて

公開用パッケージは、FFmpegの再配布条件をMagic Restorer本体から明確に分離するため、FFmpegとFFprobeを同梱しません。[FFmpeg公式ダウンロードページ](https://ffmpeg.org/download.html)からWindows向け配布元を選び、PATHへ登録するか、インストール先の`tools/ffmpeg/bin`へ配置してください。詳しくは[導入ガイド](docs/FFMPEG_SETUP.md)を参照してください。

## ダウンロード

一般利用者はGitHubのReleasesから次のいずれかを取得してください。リポジトリの「Code → Download ZIP」はソースコードであり、通常のアプリ配布物ではありません。

- `MagicRestorer-Setup-...exe`: インストーラー版
- `MagicRestorer-Portable-...zip`: インストール不要版
- `SHA256SUMS.txt`: ダウンロード検証用

このα版はコード署名されていないため、Windows SmartScreenの警告が表示される場合があります。ファイル名とSHA-256をReleasesの記載と照合してください。

## ビルド

開発には.NET 10 SDKが必要です。

```powershell
dotnet build .\MagicRestorer.sln -c Release
dotnet run --project .\src\MagicRestorer.Tests\MagicRestorer.Tests.csproj -c Release --no-build
```

公開配布物を生成するにはNSIS 3.12を導入し、次を実行します。

```powershell
.\scripts\Build-PublicRelease.ps1
```

生成先は`artifacts/release/v0.4.4-alpha.2/`です。

## プライバシー

動画処理はローカルで行い、利用統計や動画を収集しません。搭載ツール更新確認を行うと、各公式配布サイトへ通常のHTTPSアクセスが発生します。詳細は[PRIVACY.md](PRIVACY.md)を参照してください。

## 既知の制約

- HDRメタデータと10bit出力は未対応です。
- PGS/DVD等の画像字幕はMP4へ安全に変換できないため除外します。
- 画質と速度はGPU、素材、解像度、モデル、ストレージに大きく左右されます。
- 中間PNGは非常に大きくなるため、専用の一時保存フォルダを使用してください。

## ライセンス

Magic Restorer本体は[MIT License](LICENSE)です。Real-ESRGAN、RIFE、.NETおよび利用者が導入するFFmpegには、それぞれのライセンスが適用されます。[THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)を確認してください。
