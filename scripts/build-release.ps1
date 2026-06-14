<#
.SYNOPSIS
    Builds a versioned, distributable zip of SentinelAI for a GitHub Release.

.DESCRIPTION
    Produces dist\SentinelAI-<version>.zip containing everything a user needs to run the
    project (source, compose, scripts, infra, docs, README) and nothing they don't
    (node_modules, build output, git history, secrets). The resulting zip is the
    downloadable asset: unzip, then run scripts\start.bat.

.PARAMETER Version
    Release version tag. Defaults to v0.6.0.

.EXAMPLE
    ./scripts/build-release.ps1
    ./scripts/build-release.ps1 -Version v0.6.1
#>
[CmdletBinding()]
param(
    [string]$Version = 'v0.7.0'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

$distDir = Join-Path $root 'dist'
$stage   = Join-Path $env:TEMP ("sentinelai-release-" + [guid]::NewGuid().ToString('N'))
$zipPath = Join-Path $distDir "SentinelAI-$Version.zip"

New-Item -ItemType Directory -Force $distDir | Out-Null
New-Item -ItemType Directory -Force $stage   | Out-Null

Write-Host "==> Staging release files" -ForegroundColor Cyan

# robocopy mirrors the tree into staging, excluding heavy/secret/build artifacts.
# Exit codes 0-7 indicate success; 8+ is a real error.
$excludeDirs  = @('node_modules','bin','obj','.next','.git','.vs','.vscode','.ai','.claude','dist','TestResults','.turbo','out')
$excludeFiles = @('.env','.env.local','.env.*.local','*.log','*.user','*.suo','*.tsbuildinfo','private.pem','public.pem')

robocopy $root $stage /E /NFL /NDL /NJH /NJS /NP `
    /XD @excludeDirs `
    /XF @excludeFiles | Out-Null
if ($LASTEXITCODE -ge 8) {
    Write-Host "robocopy failed with code $LASTEXITCODE" -ForegroundColor Red
    Remove-Item -Recurse -Force $stage -ErrorAction SilentlyContinue
    exit 1
}

Write-Host "==> Compressing to $zipPath" -ForegroundColor Cyan
if (Test-Path $zipPath) { Remove-Item -Force $zipPath }
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zipPath -CompressionLevel Optimal

Remove-Item -Recurse -Force $stage -ErrorAction SilentlyContinue

$sizeMb = [math]::Round((Get-Item $zipPath).Length / 1MB, 1)
Write-Host ""
Write-Host "Release package built:" -ForegroundColor Green
Write-Host "  $zipPath  ($sizeMb MB)"
Write-Host "  Contents: source + docker-compose + scripts + infra + docs + README"
Write-Host "  Run after unzip: scripts\start.bat"
