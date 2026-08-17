@echo off
setlocal

set "PROJECT_DIR=D:\DynamicIsland"
set "DOTNET_EXE=%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe"

if not exist "%DOTNET_EXE%" (
    echo [Error] .NET SDK not found: %DOTNET_EXE%
    echo Run .scratch\install-dotnet.ps1 first.
    pause
    exit /b 1
)

set "DOTNET_ROOT=%LOCALAPPDATA%\Microsoft\dotnet"
set "NUGET_PACKAGES=%PROJECT_DIR%\.packages"
set "DOTNET_CLI_TELEMETRY_OPTOUT=1"

echo Starting DynamicIsland...
cd /d "%PROJECT_DIR%"
"%DOTNET_EXE%" run --project "%PROJECT_DIR%\src\DynamicIsland.App"

exit /b %ERRORLEVEL%
