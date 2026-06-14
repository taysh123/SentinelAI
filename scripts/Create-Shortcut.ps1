<#
.SYNOPSIS
    Creates a "SentinelAI" shortcut on the Desktop that launches the app (start.bat),
    so it feels like an installed desktop program.

.EXAMPLE
    ./scripts/Create-Shortcut.ps1
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root    = Split-Path -Parent $PSScriptRoot
$target  = Join-Path $root 'scripts\start.bat'
$desktop = [Environment]::GetFolderPath('Desktop')
$lnkPath = Join-Path $desktop 'SentinelAI.lnk'

$shell = New-Object -ComObject WScript.Shell
$lnk = $shell.CreateShortcut($lnkPath)
$lnk.TargetPath       = "$env:WINDIR\System32\cmd.exe"
$lnk.Arguments        = "/c `"$target`""
$lnk.WorkingDirectory = $root
$lnk.IconLocation     = "$env:WINDIR\System32\shell32.dll,15"
$lnk.Description       = 'Launch SentinelAI (AI-powered SOC Platform)'
$lnk.Save()

Write-Host "Desktop shortcut created: $lnkPath" -ForegroundColor Green
Write-Host "Double-click 'SentinelAI' on your Desktop to start the app." -ForegroundColor Cyan
