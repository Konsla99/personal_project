@echo off
setlocal
cd /d "%~dp0"

where dotnet >nul 2>&1
if errorlevel 1 (
    echo .NET SDK was not found. Install the .NET 8 SDK and try again.
    pause
    exit /b 1
)

echo Building DeskFlow app...
dotnet build "src\DeskFlow\DeskFlow.csproj" --configuration Debug
if errorlevel 1 (
    echo Build failed. Review the messages above.
    pause
    exit /b 1
)

set "APP_EXE=%~dp0src\DeskFlow\bin\Debug\net8.0-windows10.0.19041.0\DeskFlow.exe"
if not exist "%APP_EXE%" (
    echo Build succeeded, but the application executable was not found:
    echo "%APP_EXE%"
    pause
    exit /b 1
)

echo Starting DeskFlow...
start "" "%APP_EXE%"
exit /b 0
