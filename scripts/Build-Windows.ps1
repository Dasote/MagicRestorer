$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

Write-Host 'Magic Restorer: Releaseビルドを開始します。' -ForegroundColor Cyan

dotnet restore .\MagicRestorer.sln
dotnet build .\MagicRestorer.sln -c Release --no-restore

dotnet publish .\src\MagicRestorer.App\MagicRestorer.App.csproj `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=false `
    -p:DebugType=None `
    -o .\artifacts\publish\win-x64

$toolsSource = Join-Path $root 'tools'
$toolsDestination = Join-Path $root 'artifacts\publish\win-x64\tools'
if (Test-Path $toolsSource) {
    New-Item -ItemType Directory -Force -Path $toolsDestination | Out-Null
    Copy-Item (Join-Path $toolsSource '*') $toolsDestination -Recurse -Force
}

Write-Host '完了: artifacts\publish\win-x64' -ForegroundColor Green
