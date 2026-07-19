# FFmpeg / FFprobe 導入ガイド

Magic Restorer α v0.4.4の公開用インストーラーには、ライセンス上の配布条件を明確に分離するためFFmpegとFFprobeを同梱していません。動画解析と動画処理には両方が必要です。

## 日本語

1. [FFmpeg公式ダウンロードページ](https://ffmpeg.org/download.html)を開きます。
2. 「Windows EXE Files」に掲載されているWindows向け配布元を選びます。
3. `ffmpeg.exe`と`ffprobe.exe`を含む64bit版を取得します。
4. 次のどちらかでMagic Restorerから認識できるようにします。

- FFmpegをWindowsのPATHへ登録する。
- インストール先の`tools\ffmpeg\bin`へ`ffmpeg.exe`と`ffprobe.exe`を配置する。

配布元のライセンス、README、著作権表示は削除しないでください。Magic RestorerはFFmpegを別プロセスとして呼び出します。

## English

The public Magic Restorer α v0.4.4 installer does not bundle FFmpeg or FFprobe so that their distribution obligations remain clearly separate. Both tools are required for video probing and processing.

1. Open the [official FFmpeg download page](https://ffmpeg.org/download.html).
2. Choose one of the Windows providers listed under “Windows EXE Files.”
3. Download a 64-bit package containing `ffmpeg.exe` and `ffprobe.exe`.
4. Make the tools available to Magic Restorer in either way:

- Add FFmpeg to the Windows PATH.
- Place `ffmpeg.exe` and `ffprobe.exe` under `tools\ffmpeg\bin` in the Magic Restorer installation directory.

Do not remove the provider’s license, README, or copyright notices. Magic Restorer invokes FFmpeg as a separate process.
