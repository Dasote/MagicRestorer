$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

dotnet run --project .\src\MagicRestorer.App\MagicRestorer.App.csproj
