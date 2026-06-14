@echo off
REM Double-click stopper for SentinelAI (Windows). Stops containers; keeps data.
REM To also wipe all data, run:  powershell -File scripts\stop.ps1 -Volumes
setlocal
cd /d "%~dp0.."
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0stop.ps1"
echo.
pause
