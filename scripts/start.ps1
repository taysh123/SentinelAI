<#
.SYNOPSIS
    One-click launcher for SentinelAI. Brings up the full stack with Docker Compose.

.DESCRIPTION
    Idempotent and safe to re-run. On first run it:
      1. Verifies Docker is running.
      2. Creates .env from .env.example with strong random dev passwords (if missing).
      3. Generates an RS256 JWT key pair via a tiny openssl container (if missing).
      4. Builds and starts the full stack (postgres, redis, rabbitmq, api, frontend).
      5. Waits for the API to report healthy, then opens the dashboard in your browser.

    The only requirement on the host machine is Docker Desktop - no .NET SDK, Node,
    or OpenSSL needed to run the packaged demo.

.EXAMPLE
    ./scripts/start.ps1
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

function Write-Step($msg) { Write-Host "==> $msg" -ForegroundColor Cyan }
function Write-Ok($msg)   { Write-Host "    $msg" -ForegroundColor Green }
function Write-Warn2($msg) { Write-Host "    $msg" -ForegroundColor Yellow }

# Write text as UTF-8 without BOM so Docker Compose parses .env cleanly.
function Write-FileNoBom([string]$path, [string]$content) {
    $enc = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText($path, $content, $enc)
}

function New-RandomSecret([int]$len = 24) {
    $chars = 'abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789'
    -join (1..$len | ForEach-Object { $chars[(Get-Random -Maximum $chars.Length)] })
}

# Set or replace KEY=VALUE in a .env line array, returning the updated array.
function Set-EnvLine([string[]]$lines, [string]$key, [string]$value) {
    $found = $false
    $out = foreach ($line in $lines) {
        if ($line -match "^\s*$([regex]::Escape($key))\s*=") { $found = $true; "$key=$value" }
        else { $line }
    }
    if (-not $found) { $out += "$key=$value" }
    return $out
}

Write-Host ""
Write-Host "===================================================" -ForegroundColor Cyan
Write-Host "   SentinelAI  -  AI-powered SOC Platform" -ForegroundColor Cyan
Write-Host "   Starting the full stack with Docker..." -ForegroundColor DarkCyan
Write-Host "===================================================" -ForegroundColor Cyan
Write-Host ""

# --- 1. Docker check ---
# Note: native stderr must not be merged into the PowerShell error stream. Windows
# PowerShell 5.1 wraps native stderr as a terminating error under
# ErrorActionPreference='Stop' (e.g. docker's harmless seccomp warning), so we toggle
# to 'Continue' around quiet docker calls and rely on $LASTEXITCODE instead.
Write-Step "Checking Docker"
$eap = $ErrorActionPreference
$ErrorActionPreference = 'Continue'
docker info *> $null
$dockerUp = ($LASTEXITCODE -eq 0)
$ErrorActionPreference = $eap
if (-not $dockerUp) {
    Write-Host "Docker does not appear to be running. Start Docker Desktop and try again." -ForegroundColor Red
    exit 1
}
Write-Ok "Docker is running"

# --- 2. .env ---
$envPath = Join-Path $root '.env'
if (-not (Test-Path $envPath)) {
    Write-Step "Creating .env with strong random dev passwords"
    $content = Get-Content (Join-Path $root '.env.example') -Raw
    foreach ($k in 'POSTGRES_PASSWORD','REDIS_PASSWORD','RABBITMQ_PASSWORD') {
        $content = $content -replace "(?m)^$k=.*$", "$k=$(New-RandomSecret)"
    }
    Write-FileNoBom $envPath $content
    Write-Ok ".env created"
} else {
    Write-Ok ".env already exists - leaving it untouched"
}

# --- 3. JWT key pair (RS256) ---
$envLines = Get-Content $envPath
$privLine = $envLines | Where-Object { $_ -match '^\s*JWT_PRIVATE_KEY_BASE64\s*=\s*\S' }
if (-not $privLine) {
    Write-Step "Generating RS256 JWT key pair (via openssl container)"
    $keyDir = Join-Path $env:TEMP ("sentinelai-keys-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Force $keyDir | Out-Null
    $eap = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        docker run --rm -v "${keyDir}:/keys" alpine/openssl genrsa -out /keys/private.pem 2048 *> $null
        docker run --rm -v "${keyDir}:/keys" alpine/openssl rsa -in /keys/private.pem -pubout -out /keys/public.pem *> $null
        if (-not (Test-Path (Join-Path $keyDir 'public.pem'))) {
            throw "JWT key generation failed (is the 'alpine/openssl' image reachable?)."
        }
        $privB64 = [Convert]::ToBase64String([System.IO.File]::ReadAllBytes((Join-Path $keyDir 'private.pem')))
        $pubB64  = [Convert]::ToBase64String([System.IO.File]::ReadAllBytes((Join-Path $keyDir 'public.pem')))
        $envLines = Set-EnvLine $envLines 'JWT_PRIVATE_KEY_BASE64' $privB64
        $envLines = Set-EnvLine $envLines 'JWT_PUBLIC_KEY_BASE64'  $pubB64
        Write-FileNoBom $envPath (($envLines -join "`n") + "`n")
        Write-Ok "JWT keys generated and written to .env"
    } finally {
        $ErrorActionPreference = $eap
        Remove-Item -Recurse -Force $keyDir -ErrorAction SilentlyContinue
    }
} else {
    Write-Ok "JWT keys already present in .env"
}

# --- 4. Build and start the stack ---
Write-Step "Building and starting the stack (first run may take a few minutes)"
docker compose --profile app up -d --build
if ($LASTEXITCODE -ne 0) {
    Write-Host "docker compose failed. See output above." -ForegroundColor Red
    exit 1
}

# --- 5. Wait for the API to be healthy ---
Write-Step "Waiting for the API to become healthy"
$healthy = $false
for ($i = 0; $i -lt 40; $i++) {
    try {
        $r = Invoke-WebRequest -Uri 'http://localhost:5000/health' -UseBasicParsing -TimeoutSec 3
        if ($r.StatusCode -eq 200) { $healthy = $true; break }
    } catch { }
    Start-Sleep -Seconds 3
}
if (-not $healthy) {
    Write-Warn2 "API did not report healthy in time. Check logs: docker compose --profile app logs api"
} else {
    Write-Ok "API is healthy"
}

# --- 6. Open the dashboard ---
Write-Host ""
Write-Host "SentinelAI is running:" -ForegroundColor Green
Write-Host "  Dashboard : http://localhost:3000"
Write-Host "  API       : http://localhost:5000  (health: /health)"
Write-Host "  RabbitMQ  : http://localhost:15672"
Write-Host ""
Write-Host "Demo login (or click 'Sign in as demo analyst'):" -ForegroundColor Cyan
Write-Host "  Email    : admin@sentinelai.local"
Write-Host "  Password : SentinelAdmin123!"
Write-Host ""
$googleSet = Get-Content $envPath | Where-Object { $_ -match '^\s*GOOGLE_CLIENT_ID\s*=\s*\S' }
if ($googleSet) {
    Write-Host "Google sign-in: enabled (Continue with Google available)." -ForegroundColor Green
} else {
    Write-Host "Google sign-in: disabled (optional - set GOOGLE_CLIENT_ID in .env to enable)." -ForegroundColor DarkGray
}
Write-Host ""
Write-Host "Stop with: scripts\stop.bat  (or ./scripts/stop.ps1)" -ForegroundColor DarkGray
Start-Process 'http://localhost:3000' | Out-Null
