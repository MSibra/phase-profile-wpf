@echo off
setlocal
cd /d "%~dp0"
where dotnet >nul 2>nul
if errorlevel 1 (
  echo Instala el SDK de .NET 8 para Windows antes de abrir PhasePlot.
  pause
  exit /b 1
)
dotnet run --project src\PhasePlot.Wpf -c Release
if errorlevel 1 pause
