# Privacy / プライバシー

## 日本語

Magic Restorerの動画処理、AIアップスケール、フレーム補間、中間PNG生成、ログ保存は利用者のWindows PC内で実行されます。Magic Restorerは動画、音声、字幕、中間フレーム、ファイル名、利用統計を開発者へ送信しません。広告、アカウント、クラウド処理、従量課金API、遠隔測定はありません。

搭載ツールの更新確認を起動時または手動で実行すると、FFmpeg、Real-ESRGAN、RIFEの公式配布先へ通常のHTTPSリクエストを送信します。応答は最新版の確認にだけ使用し、動画データは含みません。インターネットに接続できない場合もローカル処理は継続できます。

処理ログ、設定、中断ジョブは利用者が指定した一時保存先または`%LOCALAPPDATA%\MagicRestorer`へ保存されます。アンインストーラーはこれらのユーザーデータや完成動画を削除しません。

## English

Video processing, AI upscaling, frame interpolation, intermediate PNG generation, and log storage run on the user’s Windows PC. Magic Restorer does not send videos, audio, subtitles, intermediate frames, filenames, or usage analytics to the developer. There are no ads, accounts, cloud processing, metered APIs, or telemetry.

When the startup or manual tool update check runs, Magic Restorer sends ordinary HTTPS requests to the official distribution endpoints for FFmpeg, Real-ESRGAN, and RIFE. The responses are used only to determine current versions and never contain video data. Local processing remains available when the internet is unavailable.

Settings, logs, and resumable jobs are stored in the user-selected workspace or under `%LOCALAPPDATA%\MagicRestorer`. The uninstaller does not remove these user files or completed videos.
