# Public Release Checklist

## Must pass before publishing

- [ ] Release build succeeds with zero errors.
- [ ] All automated tests pass.
- [ ] Installer and Portable ZIP contain no `ffmpeg.exe` or `ffprobe.exe`.
- [ ] Real-ESRGAN and RIFE licenses are present beside their binaries.
- [ ] .NET license and third-party notices are present.
- [ ] `release-manifest.json` matches the actual contents.
- [ ] Every release asset matches `SHA256SUMS.txt`.
- [ ] Installer works in Japanese and English.
- [ ] Installer rejects a drive root as the temporary workspace.
- [ ] Installer rejects a non-empty unrelated install folder.
- [ ] ReadMe opens only when selected on the completion page.
- [ ] App starts without a separately installed .NET runtime.
- [ ] Missing FFmpeg is reported safely and the setup guide opens correctly.
- [ ] A short real video completes after FFmpeg is installed.
- [ ] Update installation preserves settings and resumable jobs.
- [ ] Uninstall preserves completed videos, workspace files, logs, and `%LOCALAPPDATA%\MagicRestorer`.
- [ ] Release notes clearly state that the build is alpha and unsigned.
- [ ] No API keys, private paths, user videos, test outputs, or personal account information are included.

## GitHub files

- [ ] `MagicRestorer-Setup-v0.4.2-alpha.1-win-x64.exe`
- [ ] `MagicRestorer-Portable-v0.4.2-alpha.1-win-x64.zip`
- [ ] `MagicRestorer-Source-v0.4.2-alpha.1.zip`
- [ ] `SHA256SUMS.txt`
- [ ] `release-manifest.json`
- [ ] `RELEASE_NOTES.md`
