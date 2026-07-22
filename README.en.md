# Magic Restorer α v0.4.4

[日本語](README.md)

Magic Restorer is an open-source Windows desktop application for local AI video upscaling and frame interpolation. Videos and intermediate frames are not uploaded to a cloud service. Real-ESRGAN ncnn Vulkan, RIFE ncnn Vulkan, and FFmpeg are invoked as separate processes.

> This is an alpha release. Keep a separate copy of important source videos and verify your settings with a short preview before processing a full video.

## Highlights

- MP4 / MKV / MOV / AVI / WebM selection and drag-and-drop
- AI processing of only a selected start/end range using timecodes or sliders
- 2x / 4x live-action and anime upscaling with Real-ESRGAN
- Actual intermediate-frame generation with RIFE for 60 / 90 / 120 fps output
- Monitor-aware resolution and frame-rate recommendations
- Fit, letterbox, and center-crop aspect-ratio handling
- Standard / High / Highest quality and Balanced / Fast / Maximum Load performance presets
- Scene-cut protection for frame interpolation
- Multiple audio tracks, text subtitles, chapters, and metadata preservation
- Resumable jobs that reuse completed frames, completion-only progress notifications, and calibrated estimates
- Interrupted-job storage reporting and safe deletion that preserves source and output videos
- Processing history with output/log/workspace shortcuts and safe completed-job cleanup
- User-selected temporary workspace for intermediate PNGs
- Instant Japanese / English switching with saved preference
- Official tool update checks without automatic binary replacement

## Requirements

- 64-bit Windows 10 or Windows 11
- A Vulkan-capable GPU and compatible driver
- A temporary workspace with ample free space
- FFmpeg and FFprobe

The public installer and portable package are self-contained and do not require a separate .NET Desktop Runtime installation.

## FFmpeg

FFmpeg and FFprobe are deliberately not bundled so their redistribution obligations remain separate from Magic Restorer. Choose a Windows provider from the [official FFmpeg download page](https://ffmpeg.org/download.html), then add the tools to PATH or place them under `tools/ffmpeg/bin` in the Magic Restorer installation directory. See the [setup guide](docs/FFMPEG_SETUP.md).

## Download

End users should download one of these assets from GitHub Releases. “Code → Download ZIP” contains source code, not the normal application package.

- `MagicRestorer-Setup-...exe`: installer
- `MagicRestorer-Portable-...zip`: portable package
- `SHA256SUMS.txt`: download verification hashes

This alpha is unsigned and Windows SmartScreen may display a warning. Verify the filename and SHA-256 against the values shown on the GitHub Release page.

## Build

.NET 10 SDK is required for development.

```powershell
dotnet build .\MagicRestorer.sln -c Release
dotnet run --project .\src\MagicRestorer.Tests\MagicRestorer.Tests.csproj -c Release --no-build
```

Install NSIS 3.12 and run the following command to generate public packages:

```powershell
.\scripts\Build-PublicRelease.ps1
```

Artifacts are written to `artifacts/release/v0.4.4-alpha.3/`.

## Privacy

Video processing is local. Magic Restorer does not collect usage analytics or upload videos. A manual or startup tool update check makes ordinary HTTPS requests to the official distribution sites. See [PRIVACY.md](PRIVACY.md).

## Known limitations

- HDR metadata and 10-bit output are not supported yet.
- Bitmap subtitles such as PGS/DVD subtitles are excluded because they cannot be converted safely to the default MP4 output.
- Quality and speed depend heavily on the GPU, source material, resolution, model, and storage.
- Intermediate PNGs can be very large; use a dedicated temporary workspace.

## License

Magic Restorer is released under the [MIT License](LICENSE). Real-ESRGAN, RIFE, .NET, and the user-installed FFmpeg package retain their respective licenses. See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
