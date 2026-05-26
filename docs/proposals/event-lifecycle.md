# SentinelAI — Event Lifecycle

## Overview

This document traces the complete lifecycle of a security event from the moment an endpoint agent captures it, through the ingestion and detection pipeline, to the final alert appearing on an analyst's dashboard.

---

## End-to-End Flow Diagram

```
┌─────────────────────────────────────────────────────────────────────────────┐
│  ENDPOINT AGENT                                                              │
│                                                                              │
│  1. Captures process_creation event (Windows ETW / kernel driver)            │
│  2. Buffers in-memory (max 5s or 100 events)                                │
│  3. Signs batch with HMAC-SHA256(body, agent_secret)                        │
│  4. POST /api/v1/agents/{id}/events (NDJSON, gzip if >1MB)                 │
└─────────────────────────────────────────────────────────────────────────────┘
                                    │
                          TLS + JWT validation
                          HMAC-SHA256 verification
                                    │
                                    ▼
┌─────────────────────────────────────────────────────────────────────────────┐
│  INGESTION LAYER (SentinelAI.Api — EventsController)                        │
│                                                                              │
│  5. Validate agent JWT (claims: role=agent, sub=agentId)                    │
│  6. Recompute HMAC, compare with X-Agent-HMAC header                        │
│  7. Parse NDJSON line by line (streaming — no full body buffer)              │
│  8. Schema-validate each event (required fields, type enum)                 │
│  9. Stamp ingested_at = UTC NOW                                              │
│ 10. Publish each event to RabbitMQ:                                         │
│     Exchange: events.topic                                                   │
│     Routing key: events.raw.{eventType}                                     │
│ 11. Return HTTP 202 Accepted { accepted: N, rejected: M, batchId: uuid }   │
└─────────────────────────────────────────────────────────────────────────────┘
                                    │
                          RabbitMQ: events.topic
                          events.raw.* → events.normalize queue
                                    │
                                    ▼
┌─────────────────────────────────────────────────────────────────────────────┐
│  NORMALIZATION CONSUMER (Ingestion.Application — NormalizationConsumer)     │
│                                                                              │
│ 12. Read from events.normalize queue (competing consumers — scalable)       │
│ 13. Map source event type to internal NormalizedEvent schema:               │
│     - Extract: source_ip, source_user, source_host, process_name            │
│     - Normalize severity (0-100 from source severity scale)                 │
│ 14. Enrich: lookup agent's hostname, OS context from agents table           │
│ 15. Compute fingerprint = SHA-256(agentId + eventType + sourceIp +         │
│         sourceUser + processName + floor(timestamp / 60))                   │
│ 16. INSERT INTO security_events (partitioned by occurred_at)                │
│ 17. Publish to RabbitMQ:                                                    │
│     Exchange: events.topic                                                   │
│     Routing key: events.normalized.tier1 (if event in high-priority set)   │
│                  events.normalized.tier2 (all events)                       │
└─────────────────────────────────────────────────────────────────────────────┘
                                    │
                 ┌──────────────────┴──────────────────┐
                 │                                      │
         events.detect.tier1                   events.detect.tier2
                 │                                      │
                 ▼                                      ▼
┌──────────────────────────┐         ┌──────────────────────────────────┐
│  TIER 1 DETECTION         │         │  TIER 2 DETECTION                │
│  (per-event streaming)    │         │  (window-based)                  │
│                           │         │                                  │
│ 18. Load Tier 1 rules     │         │ 19. Load Tier 2 rules from      │
│     from Redis rule cache │         │     Redis rule cache             │
│ 19. For each rule:        │         │ 20. For each rule:               │
│     eval conditions       │         │     check event matches          │
│     against event fields  │         │     increment Redis counter:     │
│ 20. On match:             │         │     INCR detection:window:       │
│     Publish AlertGenerated│         │       {agentId}:{type}:{bucket} │
│                           │         │ 21. If counter > threshold:      │
│ Examples:                 │         │     Publish AlertGenerated       │
│ - SuspiciousPowerShell    │         │                                  │
│ - SuspiciousProcess       │         │ Examples:                        │
│ - MaliciousIp             │         │ - BruteForce (>5/min)           │
│ - PrivilegeEscalation     │         │ - PortScan (>20 ports/min)      │
└──────────┬───────────────┘         └───────────────┬──────────────────┘
           │                                          │
           └──────────────────┬───────────────────────┘
                              │
                    AlertGenerated published
                    Exchange: alerts.fanout
                              │
              ┌───────────────┼───────────────┐
              │               │               │
              ▼               ▼               ▼
    alerts.persist    alerts.score    alerts.stream
              │               │               │
              ▼               ▼               ▼
┌────────────────┐  ┌──────────────────┐  ┌────────────────────────────────┐
│ ALERT PERSIST  │  │ THREAT SCORING   │  │  ALERT STREAM                  │
│                │  │                  │  │                                │
│ 22. Check      │  │ 24. Compute      │  │ 26. Check Redis dedup:         │
│     Redis dedup│  │     composite    │  │     SETNX alert:dedup:         │
│     SETNX      │  │     score:       │  │       stream:{fingerprint}     │
│     alert:dedup│  │     base_sev     │  │ 27. If new: dispatch via       │
│ 23. If new:    │  │     × mitre_det  │  │     SignalR to severity group  │
│     INSERT into│  │     × prevalence │  │     Clients.Group(             │
│     alerts     │  │     × asset_crit │  │       "alerts:severity:high"   │
│                │  │     × fp_penalty │  │     ).SendAsync("ReceiveAlert")│
│ If duplicate:  │  │ 25. UPDATE       │  │ 28. If duplicate:              │
│   INCR dedup   │  │     alerts SET   │  │     increment suppress count   │
│   _count in DB │  │     threat_score │  │     (no SignalR dispatch)      │
└────────────────┘  └──────────────────┘  └────────────────────────────────┘
                                                         │
                                              Redis backplane publish
                                                         │
                                              ┌──────────▼───────────────┐
                                              │  BROWSER (Analyst)        │
                                              │                           │
                                              │ 29. SignalR client fires  │
                                              │     "ReceiveAlert" event  │
                                              │ 30. Zustand store updates │
                                              │ 31. Alert Feed re-renders │
                                              │     with new alert card   │
                                              │     (Framer Motion slide) │
                                              └───────────────────────────┘
```

---

## Tier 3 (Hourly Batch) Flow

```
┌─────────────────────────────────────────────────────────┐
│  TIER 3 BATCH JOB (Background IHostedService)           │
│  Schedule: every 60 minutes                             │
│                                                         │
│ 1. ImpossibleTravelDetector:                           │
│    SELECT user, array_agg(source_ip), array_agg(time)  │
│    FROM security_events                                 │
│    WHERE event_type = 'auth_success'                   │
│      AND occurred_at > NOW() - INTERVAL '2h'           │
│    GROUP BY source_user                                 │
│    HAVING count(*) > 1                                 │
│    → For each user: compute geo-distance               │
│    → If distance > 500km AND time_gap < 1h: alert      │
│                                                         │
│ 2. BurstAnomalyDetector:                               │
│    Compare current hour event count per agent          │
│    against 7-day rolling baseline (mean + 3σ)          │
│    → Alert if current > mean + 3σ                      │
│                                                         │
│ 3. PrevalenceBaselineJob (02:00 UTC daily):            │
│    Compute daily_avg per technique for past 7 days     │
│    → Write to Redis: scoring:baseline:{tech}:{env}     │
└─────────────────────────────────────────────────────────┘
```

---

## Alert-to-Incident Promotion Flow

```
Analyst reviews alert in Alert Feed
         │
         ▼
Selects "Create Incident" or selects multiple alerts → "Group as Incident"
         │
         ▼
POST /api/v1/incidents
{ title, severity, alertIds: [uuid1, uuid2], assignTo: uuid }
         │
         ▼
Incidents.Application — CreateIncidentCommandHandler:
  1. Validate all alertIds exist and are accessible
  2. INSERT INTO incidents
  3. Write IncidentTimeline entry: "Incident created by {analyst}"
  4. UPDATE alerts SET status = 'investigating' for each alertId
  5. Publish IncidentCreatedEvent
         │
         ▼
Browser incident board updates via REST (polling) or
future SignalR IncidentHub (post-MVP)
```

---

## AI Analysis Flow

```
Analyst clicks "Analyze with AI" on Incident Detail page
         │
         ▼
POST /api/v1/incidents/{id}/analyze
Response: text/event-stream (Server-Sent Events)
         │
         ▼
AiAnalysis.Application — IncidentAnalysisService:
  1. Load incident + timeline + linked alert summaries
  2. Aggregate MITRE techniques across all linked alerts
  3. Build prompt: system prompt (cached) + incident context
  4. Call Claude API (streaming mode)
  5. Stream tokens back to HTTP response via SSE
  6. On complete: UPDATE incidents SET ai_analysis = full_text
         │
         ▼
Browser renders streaming text token by token
in AiAnalysisPanel component (Framer Motion fade-in per token)
```

---

## Event Type Taxonomy

| Event Type | Description | Key Fields |
|-----------|-------------|-----------|
| `process_creation` | Process spawned | process_name, parent_process, command_line, integrity_level, pid |
| `network_connection` | Outbound/inbound connection | source_ip, dest_ip, dest_port, protocol, direction |
| `auth_failure` | Authentication failure | source_ip, source_user, target_host, service |
| `auth_success` | Successful authentication | source_ip, source_user, target_host, service |
| `file_operation` | File read/write/delete | file_path, operation, process_name |
| `registry_change` | Registry key/value modification | key_path, value_name, operation |
| `dns_query` | DNS resolution | query, query_type, response_ips |
| `scheduled_task` | Task created/modified/deleted | task_name, command, trigger, operation |
| `service_operation` | Service install/start/stop | service_name, operation, binary_path |
| `user_account` | Account creation/deletion/modification | account_name, operation, modified_by |
