@echo off
setlocal
cd /d "%~dp0"
where dotnet >nul 2>nul
if errorlevel 1 (
    echo Install the .NET 8 SDK or Visual Studio with .NET desktop development.
    pause
    exit /b 1
)
rem Always publish the current source, not the previously checked-in Ready binaries.
dotnet publish "Verdant.Game\Verdant.Game.csproj" -c Release -r win-x64 --self-contained false -o "Ready"
if errorlevel 1 (
    echo Build failed. The old executable was not started.
    pause
    exit /b 1
)
start "Verdant Guard" "Ready\VerdantGuard.exe"
