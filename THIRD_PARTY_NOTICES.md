# Third-Party Notices

Magic Restorer本体はMIT Licenseです。公開用パッケージに同梱する第三者コンポーネントと、利用者が別途導入するコンポーネントを以下に分けて記載します。各同梱フォルダ内の原文ライセンスを優先してください。

## 公開用パッケージに同梱

### Microsoft .NET 10 Desktop Runtime

- Project: .NET / Windows Desktop Runtime
- License: MITおよび第三者コンポーネントごとのライセンス
- Official repository: https://github.com/dotnet/runtime
- Notices: `DOTNET_LICENSE.txt`、`DOTNET_THIRD_PARTY_NOTICES.txt`

自己完結型発行物へ含まれます。パッケージ生成時に、使用したMicrosoft .NET SDKに付属するライセンス文と第三者通知をそのまま同梱します。

### Real-ESRGAN ncnn Vulkan

- Project: xinntao/Real-ESRGAN-ncnn-vulkan
- Version: v0.2.0 / 20220424 Windows release
- License: MIT
- Repository: https://github.com/xinntao/Real-ESRGAN-ncnn-vulkan
- Original release ZIP SHA-256: `ABC02804E17982A3BE33675E4D471E91EA374E65B70167ABC09E31ACB412802D`
- Included notice: `tools/realesrgan/LICENSE`

公開用パッケージには、Magic Restorerが使用する実行ファイル、ランタイムDLL、`realesr-animevideov3`および`realesrgan-x4plus`系モデルだけを含めます。デモ動画、入力サンプル、デバッグDLLは含めません。

### RIFE ncnn Vulkan

- Project: nihui/rife-ncnn-vulkan
- Version: 20221029 Windows release
- License: MIT
- Repository: https://github.com/nihui/rife-ncnn-vulkan
- Original release ZIP SHA-256: `D8E4D772D26CD8006EF0AD0BC82EB191B53C68677D1AE2F42506D74CBBBEA606`
- Included notice: `tools/rife/LICENSE`

公開用パッケージには、Magic Restorerが使用する実行ファイル、ランタイムDLL、`rife-v4.6`モデルだけを含めます。未使用の旧モデルは含めません。

## 公開用パッケージに同梱しないもの

### FFmpeg / FFprobe

- Project: FFmpeg
- License: ビルド構成によりLGPLまたはGPL
- Official site: https://ffmpeg.org/
- Official download page: https://ffmpeg.org/download.html

Magic RestorerはFFmpegとFFprobeを別プロセスとして呼び出します。公開用インストーラーとPortable版にはバイナリを同梱しません。利用者はFFmpeg公式ダウンロードページに掲載されたWindows向け配布元から取得し、その配布物のライセンス、著作権表示、ソース提供条件に従ってください。

開発環境で検証したGyan.dev Essentials Build 8.1.2は`--enable-gpl --enable-version3`の静的GPLv3ビルドです。完全に対応するソース一式をMagic Restorer側で再配布できる状態になるまでは、このバイナリをMagic Restorerの公開パッケージへ含めません。

## インストーラー生成ツール（配布物には同梱しない）

### NSIS 3.12

- Project: Nullsoft Scriptable Install System
- License: zlib/libpng、bzip2、CPLv1（コンポーネント別）
- Official site: https://nsis.sourceforge.io/

NSISはインストーラー生成時だけ使用し、コンパイラーや開発環境をMagic Restorerへ同梱しません。

## 免責

この文書は配布物の構成を明確にするための技術記録であり、法律上の助言ではありません。公開する各Releaseについて、生成された`release-manifest.json`、`SHA256SUMS.txt`、実ファイル、原文ライセンスが一致することを公開前に確認してください。
