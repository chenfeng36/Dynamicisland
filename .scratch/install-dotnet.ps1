$ErrorActionPreference = 'Stop'

$installDir = Join-Path $env:LOCALAPPDATA 'Microsoft\dotnet'
New-Item -ItemType Directory -Force -Path $installDir | Out-Null

$script = Join-Path $env:TEMP 'dotnet-install.ps1'
Invoke-WebRequest -Uri 'https://dot.net/v1/dotnet-install.ps1' -OutFile $script

& $script -Channel 10.0 -InstallDir $installDir -NoPath

Write-Host "Installed SDK to: $installDir"
