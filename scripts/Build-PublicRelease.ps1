[CmdletBinding()]
param(
    [string]$Version = "0.4.4-alpha.3",
    [string]$NsisPath = "C:\Program Files (x86)\NSIS\makensis.exe",
    [switch]$NoRestore,
    [switch]$SkipInstaller
)

$ErrorActionPreference = "Stop"
$root = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$artifactsRoot = Join-Path $root "artifacts\release"
$releaseRoot = Join-Path $artifactsRoot "v$Version"
$publishRoot = Join-Path $artifactsRoot "publish\win-x64"
$sourceStage = Join-Path $artifactsRoot "source\MagicRestorer-$Version-source"
$project = Join-Path $root "src\MagicRestorer.App\MagicRestorer.App.csproj"
$tests = Join-Path $root "src\MagicRestorer.Tests\MagicRestorer.Tests.csproj"

foreach ($path in @($releaseRoot, $publishRoot, $sourceStage))
{
    $full = [IO.Path]::GetFullPath($path)
    if (-not $full.StartsWith($artifactsRoot, [StringComparison]::OrdinalIgnoreCase))
    {
        throw "Refusing to clean a path outside the release artifacts root: $full"
    }
    if (Test-Path -LiteralPath $full) { Remove-Item -LiteralPath $full -Recurse -Force }
    New-Item -ItemType Directory -Path $full -Force | Out-Null
}

Write-Host "Building and testing Magic Restorer $Version..."
if (-not $NoRestore)
{
    dotnet restore (Join-Path $root "MagicRestorer.sln")
    if ($LASTEXITCODE -ne 0) { throw "Solution restore failed." }
    dotnet restore $project -r win-x64
    if ($LASTEXITCODE -ne 0) { throw "Windows x64 runtime restore failed." }
}
dotnet build (Join-Path $root "MagicRestorer.sln") -c Release --no-restore
if ($LASTEXITCODE -ne 0) { throw "Release build failed." }
dotnet run --project $tests -c Release --no-build
if ($LASTEXITCODE -ne 0) { throw "Automated tests failed." }

Write-Host "Publishing self-contained Windows x64 application..."
dotnet publish $project -c Release -r win-x64 --self-contained true --no-restore `
    -p:PublishSingleFile=false -p:DebugType=None -p:DebugSymbols=false -o $publishRoot
if ($LASTEXITCODE -ne 0) { throw "Self-contained publish failed." }

# FFmpeg is deliberately not redistributed in the public package. Users obtain it
# directly from a Windows provider linked by the official FFmpeg download page.
$publishedFfmpeg = Join-Path $publishRoot "tools\ffmpeg"
if (Test-Path -LiteralPath $publishedFfmpeg)
{
    Remove-Item -LiteralPath $publishedFfmpeg -Recurse -Force
}

Copy-Item -LiteralPath (Join-Path $root "LICENSE") -Destination (Join-Path $publishRoot "LICENSE.txt")
Copy-Item -LiteralPath (Join-Path $root "THIRD_PARTY_NOTICES.md") -Destination $publishRoot
Copy-Item -LiteralPath (Join-Path $root "docs\FFMPEG_SETUP.md") -Destination (Join-Path $publishRoot "FFMPEG_SETUP.txt")
Copy-Item -LiteralPath (Join-Path $root "installer\assets\ReadMe.txt") -Destination $publishRoot
Copy-Item -LiteralPath "C:\Program Files\dotnet\LICENSE.txt" -Destination (Join-Path $publishRoot "DOTNET_LICENSE.txt")
Copy-Item -LiteralPath "C:\Program Files\dotnet\ThirdPartyNotices.txt" -Destination (Join-Path $publishRoot "DOTNET_THIRD_PARTY_NOTICES.txt")

$requiredPublicFiles = @(
    "MagicRestorer.exe",
    "tools\realesrgan\realesrgan-ncnn-vulkan.exe",
    "tools\realesrgan\models\realesr-animevideov3-x2.bin",
    "tools\realesrgan\models\realesr-animevideov3-x2.param",
    "tools\realesrgan\models\realesr-animevideov3-x4.bin",
    "tools\realesrgan\models\realesr-animevideov3-x4.param",
    "tools\realesrgan\models\realesrgan-x4plus.bin",
    "tools\realesrgan\models\realesrgan-x4plus.param",
    "tools\realesrgan\models\realesrgan-x4plus-anime.bin",
    "tools\realesrgan\models\realesrgan-x4plus-anime.param",
    "tools\rife\rife-ncnn-vulkan.exe",
    "tools\rife\rife-v4.6\flownet.bin",
    "ReadMe.txt",
    "LICENSE.txt",
    "THIRD_PARTY_NOTICES.md",
    "FFMPEG_SETUP.txt"
)
foreach ($relative in $requiredPublicFiles)
{
    if (-not (Test-Path -LiteralPath (Join-Path $publishRoot $relative)))
    {
        throw "Required public file is missing: $relative"
    }
}
if (Get-ChildItem -LiteralPath $publishRoot -Recurse -File | Where-Object Name -In @("ffmpeg.exe", "ffprobe.exe"))
{
    throw "FFmpeg binaries must not be included in the public package."
}

Write-Host "Creating portable package..."
$portablePath = Join-Path $releaseRoot "MagicRestorer-Portable-v$Version-win-x64.zip"
Compress-Archive -Path (Join-Path $publishRoot "*") -DestinationPath $portablePath -CompressionLevel Optimal

Write-Host "Creating public source package..."
$sourceDirectories = @("src", "scripts", "docs", "installer", ".github")
$excludedSegments = @("bin", "obj", "artifacts", ".vs")
foreach ($directory in $sourceDirectories)
{
    $sourceDirectory = Join-Path $root $directory
    if (-not (Test-Path -LiteralPath $sourceDirectory)) { continue }
    Get-ChildItem -LiteralPath $sourceDirectory -Recurse -File -Force | ForEach-Object {
        $relative = [IO.Path]::GetRelativePath($root, $_.FullName)
        $segments = $relative -split '[\\/]'
        if (@($segments | Where-Object { $_ -in $excludedSegments }).Count -gt 0) { return }
        $destination = Join-Path $sourceStage $relative
        New-Item -ItemType Directory -Path (Split-Path $destination) -Force | Out-Null
        Copy-Item -LiteralPath $_.FullName -Destination $destination
    }
}

foreach ($file in @(
    ".gitignore", "BUILD_STATUS.md", "CODEX_START_HERE.md", "LICENSE",
    "MagicRestorer.sln", "README.md", "README.en.md", "THIRD_PARTY_NOTICES.md",
    "PRIVACY.md", "SECURITY.md", "PUBLIC_RELEASE_CHECKLIST.md"
))
{
    $source = Join-Path $root $file
    if (Test-Path -LiteralPath $source) { Copy-Item -LiteralPath $source -Destination $sourceStage }
}

foreach ($toolFile in @(
    "tools\README.md",
    "tools\realesrgan\LICENSE",
    "tools\realesrgan\README_windows.md",
    "tools\rife\LICENSE",
    "tools\rife\README.md"
))
{
    $source = Join-Path $root $toolFile
    if (-not (Test-Path -LiteralPath $source)) { continue }
    $destination = Join-Path $sourceStage $toolFile
    New-Item -ItemType Directory -Path (Split-Path $destination) -Force | Out-Null
    Copy-Item -LiteralPath $source -Destination $destination
}

$sourceZip = Join-Path $releaseRoot "MagicRestorer-Source-v$Version.zip"
$sourceParent = Split-Path $sourceStage
$sourceLeaf = Split-Path $sourceStage -Leaf
& tar.exe -a -c -f $sourceZip -C $sourceParent $sourceLeaf
if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $sourceZip))
{
    throw "Public source archive creation failed."
}

if (-not $SkipInstaller)
{
    if (-not (Test-Path -LiteralPath $NsisPath)) { throw "NSIS compiler not found: $NsisPath" }
    Write-Host "Compiling NSIS installer..."
    & $NsisPath "/INPUTCHARSET" "UTF8" "/DPUBLISH_DIR=$publishRoot" "/DOUTPUT_DIR=$releaseRoot" `
        (Join-Path $root "installer\MagicRestorer.nsi")
    if ($LASTEXITCODE -ne 0) { throw "NSIS compilation failed." }
}

$releaseNotes = Join-Path $root "docs\RELEASE_NOTES_0.4.4-alpha.3.md"
Copy-Item -LiteralPath $releaseNotes -Destination (Join-Path $releaseRoot "RELEASE_NOTES.md")
Copy-Item -LiteralPath (Join-Path $root "PUBLIC_RELEASE_CHECKLIST.md") -Destination $releaseRoot

$artifacts = Get-ChildItem -LiteralPath $releaseRoot -File |
    Where-Object { $_.Name -notin @("SHA256SUMS.txt", "release-manifest.json") }
$hashLines = foreach ($artifact in $artifacts)
{
    $hash = Get-FileHash -LiteralPath $artifact.FullName -Algorithm SHA256
    "$($hash.Hash.ToLowerInvariant())  $($artifact.Name)"
}
Set-Content -LiteralPath (Join-Path $releaseRoot "SHA256SUMS.txt") -Value $hashLines -Encoding utf8NoBOM

$manifest = [ordered]@{
    product = "Magic Restorer"
    version = $Version
    platform = "Windows 10/11 x64"
    createdUtc = [DateTime]::UtcNow.ToString("O")
    selfContainedDotNet = $true
    bundled = @("Magic Restorer", "Real-ESRGAN ncnn Vulkan v0.2.0", "RIFE ncnn Vulkan 20221029 / rife-v4.6")
    intentionallyNotBundled = @("FFmpeg", "FFprobe")
    signed = $false
    artifacts = @($artifacts | ForEach-Object { $_.Name })
}
$manifest | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $releaseRoot "release-manifest.json") -Encoding utf8NoBOM

Write-Host "Public release created: $releaseRoot"
