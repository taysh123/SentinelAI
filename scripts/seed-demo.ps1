<#
.SYNOPSIS
    Seeds realistic demo data for screenshots / demos against the running dev API.

.DESCRIPTION
    Idempotent enough for repeated runs. It:
      1. Runs the attack simulation to generate alerts.
      2. Enables AI mode (so the alert detail AI panel renders).
      3. Creates incidents across all statuses (Open / Investigating / Resolved), one built from a
         real alert with an assignment, notes, and a populated timeline.

    Requires the dev API on http://localhost:5004 (start.ps1 / dotnet run) and infra up.

.EXAMPLE
    ./scripts/seed-demo.ps1
#>
[CmdletBinding()]
param([string]$ApiBase = "http://localhost:5004/api/v1")

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

function Login {
    $body = @{ email = 'admin@aegis.local'; password = 'AegisAdmin123!' } | ConvertTo-Json
    $res = Invoke-RestMethod -Uri "$ApiBase/auth/login" -Method Post -ContentType 'application/json' -Body $body
    return $res
}

Write-Host "==> Running attack simulation (generating alerts)" -ForegroundColor Cyan
$attackApiBase = $ApiBase -replace '/api/v1$', ''
& (Join-Path $root 'scripts\Invoke-AttackSimulation.ps1') -ApiBase $attackApiBase | Out-Null
Start-Sleep -Seconds 6   # let the pipeline produce alerts

$login = Login
$h = @{ Authorization = "Bearer $($login.accessToken)" }
$me = $login.user.id

Write-Host "==> Enabling AI mode" -ForegroundColor Cyan
Invoke-RestMethod -Uri "$ApiBase/settings/platform" -Method Patch -Headers $h -ContentType 'application/json' `
    -Body (@{ aiModeEnabled = $true } | ConvertTo-Json) | Out-Null

Write-Host "==> Fetching alerts to build incidents from" -ForegroundColor Cyan
$alerts = (Invoke-RestMethod -Uri "$ApiBase/alerts?page=1&pageSize=20" -Headers $h).items
if (-not $alerts -or $alerts.Count -eq 0) {
    Write-Host "    No alerts yet - re-run after the pipeline catches up." -ForegroundColor Yellow
    return
}

function New-Incident($title, $desc, $alertIds) {
    Invoke-RestMethod -Uri "$ApiBase/incidents" -Method Post -Headers $h -ContentType 'application/json' `
        -Body (@{ title = $title; description = $desc; alertIds = $alertIds } | ConvertTo-Json)
}
function Set-Status($id, $status) {
    Invoke-RestMethod -Uri "$ApiBase/incidents/$id/status" -Method Patch -Headers $h -ContentType 'application/json' `
        -Body (@{ status = $status } | ConvertTo-Json) | Out-Null
}
function Add-Note($id, $text) {
    Invoke-RestMethod -Uri "$ApiBase/incidents/$id/notes" -Method Post -Headers $h -ContentType 'application/json' `
        -Body (@{ text = $text } | ConvertTo-Json) | Out-Null
}
function Assign-Self($id) {
    Invoke-RestMethod -Uri "$ApiBase/incidents/$id/assign" -Method Patch -Headers $h -ContentType 'application/json' `
        -Body (@{ userId = $me } | ConvertTo-Json) | Out-Null
}

$byId = @{}; foreach ($a in $alerts) { $byId[$a.alertType] = $a }
$ids  = $alerts | ForEach-Object { $_.id }

Write-Host "==> Creating incidents across statuses" -ForegroundColor Cyan

# 1. Open - brute force cluster (first two alerts)
$open1 = New-Incident "Credential attack cluster on edge gateway" `
    "Multiple authentication failures correlated to a single source within a short window." `
    @($ids | Select-Object -First 2)

# 2. Open - single high-severity
$open2 = New-Incident "Privilege escalation on workstation" `
    "Suspicious privilege escalation activity detected on an endpoint." `
    @($ids | Select-Object -First 1)

# 3. Investigating - assigned + notes + timeline
$inv = New-Incident "Possible lateral movement via PowerShell" `
    "Encoded PowerShell execution observed; investigating scope and blast radius." `
    @($ids | Select-Object -First 3)
Assign-Self $inv.id
Set-Status   $inv.id 'investigating'
Add-Note     $inv.id "Pivoted on the source host; isolating from the network pending forensics."
Add-Note     $inv.id "Confirmed encoded command decoded to a downloader stub. Escalating."

# 4. Resolved - closed out
$res = New-Incident "Port scan sweep from external host" `
    "Sequential port scan across the perimeter; source blocked and ticket closed." `
    @($ids | Select-Object -Last 1)
Assign-Self $res.id
Set-Status   $res.id 'investigating'
Add-Note     $res.id "Source IP blocked at the firewall; no follow-on activity observed."
Set-Status   $res.id 'resolved'

Write-Host ""
Write-Host "Seed complete:" -ForegroundColor Green
$sum = Invoke-RestMethod -Uri "$ApiBase/incidents/summary" -Headers $h
Write-Host "  Alerts: $($alerts.Count)   Incidents -> open=$($sum.open) investigating=$($sum.investigating) resolved=$($sum.resolved)"
Write-Host "  Investigating incident (for detail page): $($inv.id)"
