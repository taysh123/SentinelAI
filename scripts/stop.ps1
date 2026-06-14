<#
.SYNOPSIS
    Stops the SentinelAI stack.

.DESCRIPTION
    Tears down the running containers. By default the database/cache/queue volumes are
    preserved so your alerts and settings survive a restart. Pass -Volumes to also delete
    the volumes for a completely fresh start next time.

.EXAMPLE
    ./scripts/stop.ps1            # stop containers, keep data
    ./scripts/stop.ps1 -Volumes   # stop containers and wipe all data
#>
[CmdletBinding()]
param(
    [switch]$Volumes
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

if ($Volumes) {
    Write-Host "==> Stopping SentinelAI and removing volumes (all data will be lost)" -ForegroundColor Yellow
    docker compose --profile app down -v
} else {
    Write-Host "==> Stopping SentinelAI (data preserved)" -ForegroundColor Cyan
    docker compose --profile app down
}
Write-Host "    Done." -ForegroundColor Green
