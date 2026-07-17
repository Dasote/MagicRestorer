# Codex Start Here

## 目的

Magic Restorerは、古い動画や低解像度動画を自然に高画質化し、必要に応じてフレームレートを2倍にするWindowsデスクトップアプリです。

品質優先順位：

1. 出力動画の自然な画質
2. フレーム補間時の破綻抑制
3. 音声同期と処理の安定性
4. 処理速度

## 最初に行うこと

1. `docs/Magic_Restorer_v0.1_Specification.md` を読む。
2. `docs/Architecture.md` を読む。
3. `docs/Decision_Log.md` を読む。
4. `scripts/Verify-Environment.ps1` を実行する。
5. `dotnet build MagicRestorer.sln -c Release` を実行する。
6. ビルドエラーを修正する。
7. `scripts/Run-Developer.ps1` からアプリを起動する。
8. 短いテスト動画で「プレビュー」を実行する。

## 実装ルール

- Windows専用WPFアプリとして維持する。
- UIスレッドをブロックしない。
- 外部プロセスは必ずキャンセル可能にする。
- ProcessStartInfo.ArgumentListを使い、パスの手動引用を避ける。
- 入力ファイルを変更・削除しない。
- 作業ファイルは `%LOCALAPPDATA%/MagicRestorer/Jobs` に限定する。
- 失敗時は作業フォルダを残し、ログから再現可能にする。
- 第三者バイナリをリポジトリへ無断追加しない。
- 仕様変更は `docs/Decision_Log.md` に記録する。

## v0.1完了条件

- Releaseビルドが成功する。
- 動画選択とFFprobe解析が成功する。
- 10秒プレビューが完走する。
- 2倍アップスケールが完走する。
- 2倍FPS化が完走する。
- キャンセルで子プロセスを含め停止する。
- 出力に映像と音声が含まれる。
- 入力と出力の再生時間差が0.1秒以内になる。
- エラー発生時に日本語の説明とログが残る。
