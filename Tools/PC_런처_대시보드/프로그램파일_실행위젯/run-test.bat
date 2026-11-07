@echo off
setlocal

echo Batch file: %~f0

REM Prefer an explicit override, then the per-user SDK location, then PATH.
if defined PC_LAUNCHER_DOTNET_EXE if exist "%PC_LAUNCHER_DOTNET_EXE%" set "DOTNET_EXE=%PC_LAUNCHER_DOTNET_EXE%"
if not defined DOTNET_EXE set "DOTNET_EXE=%USERPROFILE%\AppData\Local\CodexTools\dotnet10\dotnet.exe"
if not exist "%DOTNET_EXE%" set "DOTNET_EXE=%LOCALAPPDATA%\CodexTools\dotnet10\dotnet.exe"
if not exist "%DOTNET_EXE%" set "DOTNET_EXE=dotnet"
echo Checking SDK with: %DOTNET_EXE%

for /f "delims=" %%V in ('"%DOTNET_EXE%" --version 2^>nul') do set "SDK_VERSION=%%V"
if not defined SDK_VERSION (
    echo Could not find a working .NET SDK. Install .NET 10 SDK or add dotnet.exe to PATH.
    pause
    exit /b 1
)

for /f "tokens=1 delims=." %%M in ("%SDK_VERSION%") do set "SDK_MAJOR=%%M"
if %SDK_MAJOR% LSS 8 (
    echo .NET SDK 8 or newer is required for development. Found SDK %SDK_VERSION%.
    echo Install a supported .NET SDK and try again.
    pause
    exit /b 1
)

set "DEV_TARGET_FRAMEWORK="
if %SDK_MAJOR% LSS 10 set "DEV_TARGET_FRAMEWORK=net%SDK_MAJOR%.0-windows"

if /i "%~1"=="--check-sdk" (
    if defined DEV_TARGET_FRAMEWORK (
        echo Development SDK check succeeded: .NET SDK %SDK_VERSION%, Debug target %DEV_TARGET_FRAMEWORK%.
    ) else (
        echo SDK check succeeded: .NET SDK %SDK_VERSION% from %DOTNET_EXE%.
    )
    exit /b 0
)

if defined DEV_TARGET_FRAMEWORK goto DevFallback

echo Using .NET SDK %SDK_VERSION% from %DOTNET_EXE%
"%DOTNET_EXE%" run --project "%~dp0PcLauncher.App\PcLauncher.App.csproj" --configuration Debug
set "APP_EXIT_CODE=%ERRORLEVEL%"
goto RunComplete

:DevFallback
set "APP_PROJECT=%~dp0PcLauncher.App\PcLauncher.App.csproj"
set "APP_EXE=%~dp0PcLauncher.App\bin\Debug\%DEV_TARGET_FRAMEWORK%\PcLauncher.App.exe"
echo Development fallback: building Debug for %DEV_TARGET_FRAMEWORK% with .NET SDK %SDK_VERSION%.
echo The project and MSIX Release target remain .NET 10.

"%DOTNET_EXE%" restore "%APP_PROJECT%" -p:TargetFramework=%DEV_TARGET_FRAMEWORK% --nologo
if errorlevel 1 (
    echo Restore failed for %DEV_TARGET_FRAMEWORK%.
    pause
    exit /b 1
)

"%DOTNET_EXE%" build "%APP_PROJECT%" --configuration Debug -p:TargetFramework=%DEV_TARGET_FRAMEWORK% --no-restore --nologo
if errorlevel 1 (
    echo Build failed for %DEV_TARGET_FRAMEWORK%.
    pause
    exit /b 1
)

if not exist "%APP_EXE%" (
    echo Development executable was not created: %APP_EXE%
    pause
    exit /b 1
)

"%APP_EXE%"
set "APP_EXIT_CODE=%ERRORLEVEL%"

:RunComplete

if not "%APP_EXIT_CODE%"=="0" echo The app exited with code %APP_EXIT_CODE%.
pause
exit /b %APP_EXIT_CODE%
