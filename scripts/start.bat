@echo off
REM Double-click launcher for SentinelAI (Windows).
REM Runs scripts\start.ps1 with an execution-policy bypass so no setup is required.
setlocal
cd /d "%~dp0.."
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0start.ps1"
echo.
pause
