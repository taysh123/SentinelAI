#Requires -Version 5.1
<#
.SYNOPSIS
    Sends attack simulation events to the SentinelAI ingestion endpoint.
.DESCRIPTION
    Exercises all four built-in detection rules by POSTing NDJSON event batches.
    Each request is signed with HMAC-SHA256 using the dev agent's plain-text secret.

    Prerequisites:
      - Docker services running  : docker compose up -d
      - Dev agent seeded in DB   : id = deadbeef-dead-beef-dead-beefdeadbeef

    Usage:
      .\scripts\Invoke-AttackSimulation.ps1
      .\scripts\Invoke-AttackSimulation.ps1 -ApiBase http://localhost:5000 -Verbose
#>
[CmdletBinding()]
param(
    [string] $ApiBase  = "http://localhost:5004",
    [string] $AgentId  = "deadbeef-dead-beef-dead-beefdeadbeef",
    [string] $HmacSecret = "dev-agent-hmac-secret-change-in-production"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$IngestUrl = "$ApiBase/api/v1/agents/$AgentId/events"

# ── Helper: compute HMAC-SHA256 and return lowercase hex ─────────────────────
function Get-HmacHex {
    param([byte[]] $KeyBytes, [byte[]] $BodyBytes)
    $hmac = [System.Security.Cryptography.HMACSHA256]::new($KeyBytes)
    $hash = $hmac.ComputeHash($BodyBytes)
    $hmac.Dispose()
    return [System.BitConverter]::ToString($hash).Replace("-", "").ToLowerInvariant()
}

# ── Helper: POST one NDJSON batch ─────────────────────────────────────────────
# Uses HttpWebRequest to write raw bytes — Invoke-WebRequest coerces [byte[]] to
# "System.Byte[]" string in WPS 5.1, producing an empty/wrong body and HMAC mismatch.
function Send-Events {
    param([string] $ScenarioName, [string[]] $EventLines)

    $body      = ($EventLines -join "`n")
    $bodyBytes = [System.Text.Encoding]::UTF8.GetBytes($body)
    $keyBytes  = [System.Text.Encoding]::UTF8.GetBytes($HmacSecret)
    $hmacHex   = Get-HmacHex -KeyBytes $keyBytes -BodyBytes $bodyBytes

    Write-Verbose "  Body       : $($bodyBytes.Length) bytes"
    Write-Verbose "  X-Agent-HMAC: $hmacHex"

    $req = [System.Net.HttpWebRequest]::Create($IngestUrl)
    $req.Method        = "POST"
    $req.ContentType   = "application/x-ndjson"
    $req.ContentLength = $bodyBytes.Length
    $req.Headers.Add("X-Agent-HMAC", $hmacHex)

    $stream = $req.GetRequestStream()
    $stream.Write($bodyBytes, 0, $bodyBytes.Length)
    $stream.Close()

    try {
        $resp   = $req.GetResponse()
        $status = [int]$resp.StatusCode
        $resp.Close()
    } catch [System.Net.WebException] {
        $errResp = $_.Exception.Response -as [System.Net.HttpWebResponse]
        $status  = if ($errResp) { [int]$errResp.StatusCode } else { 0 }
    }

    $icon = if ($status -eq 202) { "[OK]" } else { "[!!]" }
    Write-Host "$icon  $ScenarioName  →  HTTP $status"
    return $status
}

$now = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")

Write-Host ""
Write-Host "SentinelAI Attack Simulation"
Write-Host "Target : $IngestUrl"
Write-Host "Agent  : $AgentId"
Write-Host ""

# ── 1. Brute-Force Login (rule: T1110.001 — 5+ auth_failure from same IP/60s) ─
$bruteForceEvents = 1..6 | ForEach-Object {
    @"
{"event_type":"auth_failure","occurred_at":"$now","severity":50,"raw_data":{"attempt":$_},"source_ip":"10.10.10.1","source_user":"administrator","source_host":null,"process_name":null,"dest_ip":null}
"@.Trim()
}
Send-Events "Brute-Force Login (6x auth_failure, same IP)" $bruteForceEvents

Start-Sleep -Milliseconds 300

# ── 2. Suspicious PowerShell (rule: T1059.001 — encoded command pattern) ──────
$psEvent = @'
{"event_type":"powershell_execution","occurred_at":"__NOW__","severity":60,"raw_data":{"cmd":"powershell.exe -ExecutionPolicy Bypass -EncodedCommand dABlAHMAdAA="},"source_ip":null,"source_user":"CORP\\jsmith","source_host":"WKSTN-042","process_name":"powershell.exe","dest_ip":null}
'@.Trim().Replace("__NOW__", $now)
Send-Events "Suspicious PowerShell (-EncodedCommand)" @($psEvent)

Start-Sleep -Milliseconds 300

# ── 3. Port Scan (rule: T1046 — 20+ distinct dest ports from same IP/60s) ─────
$portScanEvents = 20..41 | ForEach-Object {
    @"
{"event_type":"port_scan_detected","occurred_at":"$now","severity":50,"raw_data":{"dest_port":$_},"source_ip":"10.10.10.2","source_user":null,"source_host":null,"process_name":null,"dest_ip":"192.168.1.50"}
"@.Trim()
}
Send-Events "Port Scan (22 events, distinct ports 20-41)" $portScanEvents

Start-Sleep -Milliseconds 300

# ── 4. Privilege Escalation (rule: T1548 — atomic on any priv_esc event) ──────
$privEscEvent = @"
{"event_type":"privilege_escalation","occurred_at":"$now","severity":80,"raw_data":{"technique":"token_impersonation","target_process":"lsass.exe"},"source_ip":null,"source_user":"CORP\\jsmith","source_host":"WKSTN-042","process_name":"cmd.exe","dest_ip":null}
"@.Trim()
Send-Events "Privilege Escalation (T1548, cmd.exe)" @($privEscEvent)

Write-Host ""
Write-Host "Done. All scenarios submitted."
Write-Host ""
Write-Host "Expected pipeline flow:"
Write-Host "  POST /events (202)"
Write-Host "    → RabbitMQ: events.normalize"
Write-Host "    → RabbitMQ: events.detect"
Write-Host "    → RabbitMQ: alerts.score"
Write-Host "    → RabbitMQ: alerts.stream"
Write-Host "    → SignalR broadcast to SOC dashboard"
Write-Host ""
Write-Host "Check:"
Write-Host "  API logs   : docker compose logs api -f"
Write-Host "  RabbitMQ   : http://localhost:15672  (guest/guest)"
Write-Host "  Dashboard  : http://localhost:3000"
