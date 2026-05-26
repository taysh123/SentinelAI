# SentinelAI — Detection Engine Design

## Overview

The Detection Engine is the core analytical component of SentinelAI. It evaluates normalized security events against a library of detection rules, maintains stateful sliding window counters in Redis, and generates alert signals when rule conditions are met.

The engine is implemented as the `Detection` bounded context and follows the principle: **detectors are isolated, the engine orchestrates.**

---

## Architecture

```
                    ┌───────────────────────────────┐
                    │       DetectionEngine          │
                    │                                │
  EventNormalized   │  ┌──────────┐  ┌────────────┐ │   AlertGenerated
  (RabbitMQ) ──────►│  │RuleCache │  │  Detector  │ │──────────────────►
                    │  │ (Redis)  │  │ Orchestrator│ │   (RabbitMQ)
                    │  └──────────┘  └─────┬──────┘ │
                    │                      │        │
                    │           ┌──────────▼──────┐ │
                    │           │   IDetector[]   │ │
                    │           │                 │ │
                    │           │ BruteForce      │ │
                    │           │ PowerShell      │ │
                    │           │ PortScan        │ │
                    │           │ ImpossTravel    │ │
                    │           │ PrivEscalation  │ │
                    │           │ SuspProcess     │ │
                    │           │ BurstAnomaly    │ │
                    │           │ MaliciousIp     │ │
                    │           └─────────────────┘ │
                    └───────────────────────────────┘
                                     │
                              ┌──────▼──────┐
                              │   Redis     │
                              │ (window     │
                              │  state)     │
                              └─────────────┘
```

---

## Rule Tiers

| Tier | Evaluation Mode | Latency Target | Trigger |
|------|----------------|----------------|---------|
| **1** | Per-event streaming | < 500ms | RabbitMQ consumer: `events.detect.tier1` |
| **2** | Window-based (Redis sliding window) | < 5 minutes | RabbitMQ consumer: `events.detect.tier2` |
| **3** | Hourly batch (scheduled) | ~ 1 hour | Background `IHostedService` |

**Tier 1** rules evaluate each event independently. No state required. Examples: suspicious command-line patterns, known malicious process names, malicious IP matches.

**Tier 2** rules require counting events over a time window. State stored as Redis sorted sets or counters. Examples: brute force (N failures/minute), port scan (M distinct ports/minute).

**Tier 3** rules require cross-event correlation or statistical baseline comparison. Evaluated hourly as batch queries against PostgreSQL. Examples: impossible travel (geo-distance between logins), burst anomaly (volume > N standard deviations above baseline).

---

## Rule DSL (JSON)

Rules are stored in the `detection_rules` table as JSONB. The DSL is Sigma-compatible for portability.

### Structure

```json
{
  "rule_id": "brute-force-rdp-001",
  "name": "RDP Brute Force Detection",
  "description": "Detects repeated RDP authentication failures from the same source IP",
  "tier": 2,
  "category": "credential_access",
  "severity": 75,
  "mitre_techniques": ["T1110.001"],

  "conditions": [
    { "field": "event_type", "op": "eq", "value": "auth_failure" },
    { "field": "normalized.service", "op": "in", "value": ["rdp", "winrm"] }
  ],

  "window": {
    "seconds": 60,
    "threshold": 5,
    "group_by": ["source_ip"],
    "count_distinct": null
  },

  "alert_title": "RDP Brute Force from {{source_ip}}",
  "alert_description": "{{count}} failed RDP authentication attempts in {{window_seconds}}s"
}
```

### Supported Operators

| Op | Description |
|----|-------------|
| `eq` | Exact match |
| `neq` | Not equal |
| `in` | Value in list |
| `contains` | String contains |
| `regex` | Regular expression match |
| `gt` / `lt` / `gte` / `lte` | Numeric comparison |
| `exists` | Field is present and non-null |
| `cidr` | IP address within CIDR range |

### Tier 1 Rule Example (PowerShell)

```json
{
  "rule_id": "suspicious-powershell-001",
  "tier": 1,
  "conditions": [
    { "field": "event_type", "op": "eq", "value": "process_creation" },
    { "field": "normalized.process_name", "op": "in", "value": ["powershell.exe", "pwsh.exe"] },
    {
      "op": "or",
      "conditions": [
        { "field": "normalized.command_line", "op": "regex", "value": "-[Ee]nc(odedCommand)?\\s+[A-Za-z0-9+/]{20,}" },
        { "field": "normalized.command_line", "op": "contains", "value": "IEX" },
        { "field": "normalized.command_line", "op": "contains", "value": "DownloadString" },
        { "field": "normalized.command_line", "op": "regex", "value": "\\[System\\.Convert\\]::FromBase64String" }
      ]
    }
  ],
  "severity": 85,
  "mitre_techniques": ["T1059.001"]
}
```

---

## Built-in Detectors

### 1. BruteForceDetector

**Detects**: Repeated authentication failures from the same source.

**Logic**:
- Event filter: `event_type = auth_failure`
- State: Redis counter `detection:window:{agentId}:auth_failure:{sourceIp}:{minuteBucket}`
- Alert when: counter > threshold (configurable, default: 5/min)
- Group by: `source_ip`
- MITRE: T1110.001 (Brute Force: Password Guessing)

**Redis key expiry**: 2 minutes (window + buffer)

### 2. SuspiciousPowerShellDetector

**Detects**: Encoded commands, download cradles, AMSI bypass patterns, reflection.

**Logic** (Tier 1 — per event):
- Event filter: `event_type = process_creation` AND `process_name in [powershell.exe, pwsh.exe]`
- Pattern matching on `command_line` field:
  - Base64-encoded `-EncodedCommand` argument
  - `IEX` (Invoke-Expression)
  - `DownloadString`, `WebClient`, `WebRequest`
  - `[System.Reflection.Assembly]::Load`
  - AMSI bypass: `AmsiScanBuffer`, `amsiInitFailed`
- MITRE: T1059.001

### 3. PortScanDetector

**Detects**: Single source IP connecting to many distinct destination ports in a short window.

**Logic**:
- Event filter: `event_type = network_connection`
- State: Redis HyperLogLog `detection:portscan:{agentId}:{sourceIp}:{minuteBucket}` — PFADD destination ports
- Alert when: estimated distinct port count > threshold (default: 20/min)
- MITRE: T1046 (Network Service Discovery)

**Why HyperLogLog**: Cardinality estimation with O(1) memory, perfect for port count approximation at scale.

### 4. ImpossibleTravelDetector

**Detects**: Same user authenticated from two geographically distant locations within an impossible timeframe.

**Logic** (Tier 3 — hourly batch):
- Query: successful logins grouped by user in past 2 hours
- For each user with ≥2 logins: compute geographic distance from IP geolocation
- If distance > 500km AND time_diff < 1 hour → alert
- MITRE: T1078 (Valid Accounts)

### 5. PrivilegeEscalationDetector

**Detects**: Process spawned with elevated privileges from a non-privileged parent process.

**Logic** (Tier 1):
- Event filter: `event_type = process_creation`
- Conditions: `integrity_level in [High, System]` AND `parent_integrity_level in [Medium, Low]`
- Special case: `cmd.exe` or `powershell.exe` spawned by `explorer.exe` with elevated token
- MITRE: T1548 (Abuse Elevation Control Mechanism)

### 6. SuspiciousProcessDetector

**Detects**: Living-off-the-land binary (LOLBin) abuse patterns.

**Logic** (Tier 1):
- Event filter: `event_type = process_creation`
- Match process name against LOLBin list with suspicious argument patterns:
  - `certutil.exe -decode` or `certutil.exe -urlcache -f`
  - `mshta.exe` with remote URL
  - `regsvr32.exe /s /n /u /i:http`
  - `wmic.exe process call create`
  - `bitsadmin.exe /transfer`
- MITRE: T1218 (System Binary Proxy Execution)

### 7. BurstAnomalyDetector

**Detects**: Sudden spike in event volume from an agent (potential data exfiltration, ransomware, or misconfigured logging).

**Logic** (Tier 3 — hourly batch):
- Compute rolling 7-day hourly event count baseline per agent per event type
- Alert when current hour count > baseline_mean + (3 × baseline_stddev)
- Minimum baseline: 7 days of data required before alerting
- MITRE: T1530 (Data from Cloud Storage), T1486 (Data Encrypted for Impact)

### 8. MaliciousIpDetector

**Detects**: Network connections to/from known malicious IP addresses.

**Logic** (Tier 1):
- Event filter: `event_type = network_connection`
- Lookup source_ip and destination_ip against Redis Bloom filter seeded from CTI feed
- Bloom filter: acceptable false positive rate 0.1% (minimize analyst fatigue)
- CTI feed updated daily (Tier 3 job)
- MITRE: T1071 (Application Layer Protocol)

---

## Detection State Management (Redis)

### Sliding Window Pattern

```
Key:  detection:window:{agentId}:{eventType}:{groupValue}:{windowBucket}
Type: String (INCR)
TTL:  window_seconds × 2

windowBucket = floor(unix_timestamp / window_seconds)
```

**Atomic evaluation** (Lua script to avoid race conditions):
```lua
local key = KEYS[1]
local ttl = ARGV[1]
local count = redis.call('INCR', key)
redis.call('EXPIRE', key, ttl)
return count
```

### Rule Cache

Active detection rules are cached in Redis as a serialized list:
- Key: `rules:active:tier{N}` (N = 1, 2, 3)
- Updated when a rule is created, modified, or status-changed
- TTL: none (invalidated explicitly on rule change)
- Fallback: if Redis unavailable, rules loaded from PostgreSQL directly

---

## IDetector Interface

```csharp
public interface IDetector
{
    string DetectorId { get; }
    int SupportedTier { get; }
    bool CanEvaluate(NormalizedEvent @event);
    Task<DetectionResult?> EvaluateAsync(
        NormalizedEvent @event,
        DetectionContext context,
        CancellationToken ct);
}

public record DetectionResult(
    string RuleId,
    string Title,
    string Description,
    int Severity,
    string[] MitreTechniques,
    Guid[] TriggeringEventIds,
    Dictionary<string, object> Enrichment
);
```

Each detector is registered with DI as `IDetector`. The orchestrator resolves all `IDetector` implementations and filters by `SupportedTier` and `CanEvaluate` before calling `EvaluateAsync`.

---

## Rule Lifecycle

```
Draft → Test → Active → Deprecated
              ↑
        (dry-run against
         historical events)
```

- `Draft`: created, not evaluated
- `Test`: evaluated but alerts not sent to analysts (logged internally for tuning)
- `Active`: fully evaluated, alerts generated and streamed
- `Deprecated`: excluded from evaluation, retained for audit

All rule status changes write to `audit_log`.

---

## Performance Targets

| Metric | Target |
|--------|--------|
| Tier 1 event-to-alert latency | < 500ms P99 |
| Tier 2 window evaluation latency | < 5 minutes |
| Rule evaluation throughput | 10K events/sec per consumer instance |
| Redis window state lookup | < 2ms P99 |
| Rule cache load on startup | < 100ms |

---

## Testing Strategy for Detection Logic

Every detector must have:
1. **Unit tests**: isolated detector class, mocked Redis state, test cases for true positive and false negative
2. **Rule test runner**: `POST /api/v1/rules/{id}/test` dry-runs a rule against the last N hours of historical events and reports match rate, projected alert volume, and sample matches
3. **False positive rate tracking**: `detection_rules.false_positive_rate` updated when analysts mark alerts as false positive — used in threat scoring penalty

See `docs/testing-strategy.md` for full testing approach.
