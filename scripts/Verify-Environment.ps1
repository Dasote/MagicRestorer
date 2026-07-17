$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent $PSScriptRoot

function Show-Check($name, $path) {
    if (Test-Path $path) {
        Write-Host "[OK] $name : $path" -ForegroundColor Green
    } else {
        Write-Host "[NG] $name : $path" -ForegroundColor Yellow
    }
}

function Show-ToolCheck($name, $localPath, $commandName) {
    if (Test-Path $localPath) {
        Write-Host "[OK] $name : $localPath" -ForegroundColor Green
        return
    }

    $command = Get-Command $commandName -ErrorAction SilentlyContinue
    if ($null -ne $command) {
        Write-Host "[OK] $name : $($command.Source) (PATH)" -ForegroundColor Green
    } else {
        Write-Host "[NG] $name : $localPath またはPATHへ配置してください。" -ForegroundColor Yellow
    }
}

Write-Host '=== Magic Restorer Environment Check ===' -ForegroundColor Cyan

try {
    $dotnet = & dotnet --version 2>$null
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($dotnet)) {
        throw '.NET SDK version could not be resolved.'
    }
    Write-Host "[OK] .NET SDK : $dotnet" -ForegroundColor Green
} catch {
    Write-Host '[NG] .NET SDKが見つかりません。' -ForegroundColor Yellow
}

$desktopRuntimes = @(& dotnet --list-runtimes 2>$null | Select-String '^Microsoft.WindowsDesktop.App ')
if ($desktopRuntimes.Count -gt 0) {
    Write-Host "[OK] Windows Desktop Runtime : $($desktopRuntimes[-1].Line)" -ForegroundColor Green
} else {
    Write-Host '[NG] Windows Desktop Runtimeが見つかりません。' -ForegroundColor Yellow
}

Show-ToolCheck 'FFmpeg' (Join-Path $root 'tools\ffmpeg\bin\ffmpeg.exe') 'ffmpeg.exe'
Show-ToolCheck 'FFprobe' (Join-Path $root 'tools\ffmpeg\bin\ffprobe.exe') 'ffprobe.exe'
Show-ToolCheck 'Real-ESRGAN' (Join-Path $root 'tools\realesrgan\realesrgan-ncnn-vulkan.exe') 'realesrgan-ncnn-vulkan.exe'
Show-ToolCheck 'RIFE' (Join-Path $root 'tools\rife\rife-ncnn-vulkan.exe') 'rife-ncnn-vulkan.exe'

$vulkanInfo = Get-Command 'vulkaninfo.exe' -ErrorAction SilentlyContinue
if ($null -ne $vulkanInfo) {
    Write-Host "[OK] Vulkan : $($vulkanInfo.Source)" -ForegroundColor Green
} else {
    Write-Host '[NG] Vulkanランタイムを確認できません。' -ForegroundColor Yellow
}

$ffmpeg = Get-Command 'ffmpeg.exe' -ErrorAction SilentlyContinue
if ($null -ne $ffmpeg) {
    $encoders = & $ffmpeg.Source -hide_banner -encoders 2>&1 | Out-String
    if ($encoders -match 'hevc_nvenc') {
        Write-Host '[OK] NVENC : hevc_nvencを検出しました。' -ForegroundColor Green
    } else {
        Write-Host '[NG] NVENC : hevc_nvencを検出できません。libx264を使用します。' -ForegroundColor Yellow
    }
}

Write-Host ''
Write-Host 'PATH上の候補:' -ForegroundColor Cyan
where.exe ffmpeg.exe 2>$null
where.exe ffprobe.exe 2>$null
where.exe realesrgan-ncnn-vulkan.exe 2>$null
where.exe rife-ncnn-vulkan.exe 2>$null
