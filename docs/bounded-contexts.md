# SentinelAI — Bounded Contexts

## Design Principles

Each bounded context is a self-contained module with:
- Its own domain entities and value objects
- Its own database tables (no shared tables between contexts)
- Its own RabbitMQ consumers and publishers
- Its own Application layer services
- Its own Infrastructure layer (repositories, external clients)

**Cross-context communication rules:**
- Contexts **never** import domain entities from each other
- Communication is via integration events (RabbitMQ) or DTOs returned from API calls
- `SharedKernel` contains only interfaces and cross-cutting abstractions — no business logic
- Each context registers itself in `IServiceCollection` via a single `Add{Context}Module()` extension method

---

## Context Map

```
                    ┌──────────┐
                    │  Auth    │
                    │ (User,   │
                    │  Token)  │
                    └────┬─────┘
                         │ provides identity
              ┌──────────┴──────────┐
              │                     │
         ┌────▼─────┐         ┌─────▼────┐
         │  Agents  │         │  (RBAC)  │
         │ (Agent,  │         │          │
         │ Policy)  │         └──────────┘
         └────┬─────┘
              │ AgentRegistered
              │ EventReceived
         ┌────▼─────┐
         │ Ingestion│
         │(RawEvent,│
         │NormEvent)│
         └────┬─────┘
              │ EventNormalized (RabbitMQ)
         ┌────▼──────┐
         │ Detection │
         │(Rule,     │
         │ Context)  │
         └────┬──────┘
              │ AlertGenerated (RabbitMQ fanout)
    ┌─────────┼──────────┐
    │         │          │
┌───▼──┐  ┌──▼────────┐ ┌▼──────────────┐
│Alerts│  │ThreatScore│ │   Incidents   │
└───┬──┘  └──────────-┘ └───────┬───────┘
    │                            │ IncidentCreated
    │                       ┌────▼──────┐
    └──────────────────────►│ AiAnalysis│
                             └──────────┘
```

---

## 1. Auth

**Responsibility**: User identity, authentication, JWT lifecycle, RBAC enforcement.

**Owns**:
- `users` table
- `refresh_tokens` table

**Domain Entities**: `User`, `RefreshToken`, `Role` (enum)

**Integration Events Emitted**:
- `UserLoggedIn { UserId, Email, Role, Timestamp }`
- `TokenRevoked { UserId, Jti, Timestamp }`

**API Endpoints**:
- `POST /api/v1/auth/login`
- `POST /api/v1/auth/refresh`
- `POST /api/v1/auth/logout`
- `GET  /api/v1/auth/me`

**Depends On**: SharedKernel only

**Anti-corruption**: Other contexts receive user identity via JWT claims (`ClaimsPrincipal`), not by querying the Auth module's database.

---

## 2. Agents

**Responsibility**: Agent lifecycle — registration, heartbeat tracking, policy configuration delivery, offline detection.

**Owns**:
- `agents` table
- `agent_policies` table (future)

**Domain Entities**: `Agent`, `AgentPolicy`, `AgentStatus` (enum)

**Integration Events Emitted**:
- `AgentRegistered { AgentId, HostId, OsType, Timestamp }`
- `HeartbeatReceived { AgentId, PolicyVersion, Timestamp }`
- `AgentOffline { AgentId, LastSeen, Timestamp }`

**API Endpoints**:
- `POST /api/v1/agents/register`
- `POST /api/v1/agents/{id}/heartbeat`
- `GET  /api/v1/agents/{id}/policy`
- `GET  /api/v1/agents`
- `GET  /api/v1/agents/{id}`
- `PATCH /api/v1/agents/{id}/status`

**Background Jobs**:
- `AgentOfflineDetectionJob` — runs every 5 minutes, marks agents offline if heartbeat missed for >15 minutes

**Depends On**: Auth (for JWT validation of enrollment tokens)

---

## 3. Ingestion

**Responsibility**: Accept raw event batches from agents, validate, normalize to internal schema, persist, and route for detection.

**Owns**:
- `security_events` table (partitioned by month)

**Domain Entities**: `RawEvent`, `NormalizedEvent`, `EventFingerprint`

**Integration Events Emitted**:
- `EventReceived { BatchId, AgentId, EventCount, Timestamp }`
- `EventNormalized { EventId, EventType, AgentId, Severity, Timestamp }` (one per event → detection queue)

**API Endpoints**:
- `POST /api/v1/agents/{id}/events` (NDJSON batch, max 10K events)

**Pipeline Stages**:
1. JWT + HMAC validation (middleware, synchronous)
2. NDJSON parse + schema validation
3. Enqueue to `events.normalize` (RabbitMQ) — HTTP returns 202 immediately
4. `NormalizationConsumer`: map to internal schema, compute fingerprint, enrich
5. Persist to `security_events`
6. Publish `EventNormalized` to `events.detect.tier1` and `events.detect.tier2`

**Depends On**: Agents (validates agent exists and is active)

---

## 4. Detection

**Responsibility**: Evaluate detection rules against normalized events and sliding window state; generate alerts when rules match.

**Owns**:
- `detection_rules` table
- Redis keys: `detection:window:{agentId}:{eventType}:{window}`

**Domain Entities**: `DetectionRule`, `EvaluationContext`, `RuleMatch`

**Domain Interfaces**: `IDetector` — implemented by each detector class

**Integration Events Emitted**:
- `AlertGenerated { AlertId, RuleId, AgentId, EventIds[], Severity, MitreTechniques[], Timestamp }`
- `RuleTriggered { RuleId, RuleName, Tier, Timestamp }`

**Detection Tiers**:
| Tier | Mode | Latency | Examples |
|------|------|---------|---------|
| 1 | Per-event streaming | <500ms | SuspiciousPowerShell, MaliciousHash |
| 2 | Window-based (Redis) | <5min | BruteForce, PortScan |
| 3 | Hourly batch | ~1hr | ImpossibleTravel, BurstAnomaly |

**Built-in Detectors**:
- `BruteForceDetector`
- `SuspiciousPowerShellDetector`
- `PortScanDetector`
- `ImpossibleTravelDetector`
- `PrivilegeEscalationDetector`
- `SuspiciousProcessDetector`
- `BurstAnomalyDetector`
- `MaliciousIpDetector`

**Depends On**: Ingestion (via RabbitMQ — no direct call)

---

## 5. Alerts

**Responsibility**: Persist generated alerts, deduplicate, manage alert status lifecycle, and stream to connected analysts via SignalR.

**Owns**:
- `alerts` table
- Redis keys: `alert:dedup:{fingerprint}` (TTL: 5min)

**Domain Entities**: `Alert`, `AlertGroup`, `AlertStatus` (enum)

**Integration Events Emitted**:
- `AlertDispatched { AlertId, Severity, ThreatScore, Timestamp }`
- `AlertAcknowledged { AlertId, AnalystId, Timestamp }`
- `AlertStatusChanged { AlertId, OldStatus, NewStatus, AnalystId, Timestamp }`

**API Endpoints**:
- `GET  /api/v1/alerts`
- `GET  /api/v1/alerts/{id}`
- `PATCH /api/v1/alerts/{id}/status`
- `PATCH /api/v1/alerts/{id}/assign`
- `POST /api/v1/alerts/{id}/comment`

**SignalR**:
- Hub: `/hubs/alerts`
- Server→Client: `ReceiveAlert(AlertDto)`, `AlertUpdated(AlertDto)`
- Client→Server: `SubscribeToAlerts(severityFilter)`, `AcknowledgeAlert(alertId)`

**Consumers**:
- `AlertPersistConsumer` — writes to DB, checks Redis dedup
- `AlertStreamConsumer` — dedup check, routes to SignalR hub groups

**Depends On**: Detection (via RabbitMQ fanout)

---

## 6. Incidents

**Responsibility**: Group related alerts into incidents, manage incident lifecycle, and own the analyst investigation workflow.

**Owns**:
- `incidents` table
- `incident_timeline` table

**Domain Entities**: `Incident`, `IncidentTimeline`, `IncidentStatus` (enum)

**Integration Events Emitted**:
- `IncidentCreated { IncidentId, Severity, AlertIds[], Timestamp }`
- `IncidentEscalated { IncidentId, OldSeverity, NewSeverity, Timestamp }`
- `IncidentResolved { IncidentId, Resolution, AnalystId, Timestamp }`

**API Endpoints**:
- `GET  /api/v1/incidents`
- `GET  /api/v1/incidents/{id}`
- `POST /api/v1/incidents`
- `PATCH /api/v1/incidents/{id}/status`
- `POST /api/v1/incidents/{id}/analyze`
- `GET  /api/v1/incidents/{id}/timeline`

**Depends On**: Alerts (alert IDs linked, but no entity import)

---

## 7. ThreatScoring

**Responsibility**: Compute composite threat scores for generated alerts using severity, MITRE technique detectability, prevalence anomaly, and asset criticality.

**Owns**:
- Redis keys: `scoring:baseline:{technique}:{env}` (daily computed baselines)
- `mitre_techniques` reference data (seeded, read-only)

**Domain Entities**: `ThreatScore`, `MitreMapping`, `PrevalenceBaseline`

**Integration Events Emitted**:
- `ScoreComputed { AlertId, ThreatScore, ScoreBreakdown, Timestamp }`

**Scoring Formula**:
```
threat_score = clamp(
  (rule_severity / 100)
  × mitre_detectability_factor
  × prevalence_anomaly_factor
  × asset_criticality_multiplier
  × (1 - false_positive_penalty)
, 0.0, 1.0)
```

**Background Jobs**:
- `PrevalenceBaselineJob` — daily, computes rolling 7-day technique frequency per environment

**Consumers**:
- `ThreatScoringConsumer` — subscribes to `alerts.fanout`, computes and persists score

**Depends On**: Detection (via RabbitMQ fanout)

---

## 8. AiAnalysis

**Responsibility**: Generate AI-powered incident analysis narratives using Claude API, summarizing attack chain, impacted assets, recommended remediation, and MITRE technique attribution.

**Owns**:
- `ai_analysis_requests` table (future — tracks request/response lifecycle)

**Domain Entities**: `AnalysisRequest`, `AnalysisResult`

**API Endpoints**:
- `POST /api/v1/incidents/{id}/analyze` — triggers analysis, returns streaming response

**Integration Events Emitted**:
- `AnalysisCompleted { IncidentId, Summary, Timestamp }`

**Claude API Usage**:
- Model: `claude-sonnet-4-6` (default), configurable per environment
- Prompt caching: system prompt cached (>1024 tokens)
- Streaming: server-sent events forwarded to browser client
- Input: incident detail, timeline, linked alert summaries, MITRE techniques

**Depends On**: Incidents (reads incident + timeline via repository interface)

---

## SharedKernel

**Contains**: Interfaces only — no entities, no services, no business logic.

```
SentinelAI.SharedKernel/
├── Events/
│   ├── IDomainEvent.cs
│   └── IIntegrationEvent.cs
├── Messaging/
│   ├── IEventBus.cs
│   └── IRabbitMQPublisher.cs
├── Security/
│   ├── PolicyNames.cs          (const strings for RBAC policy names)
│   └── ClaimsExtensions.cs     (UserId/Role helpers on ClaimsPrincipal)
├── Persistence/
│   ├── IRepository<T>.cs
│   └── IUnitOfWork.cs
├── Observability/
│   └── LoggerExtensions.cs     (correlation ID helpers)
└── Audit/
    ├── IAuditLog.cs
    └── AuditEntry.cs
```

**Rule**: If a file in SharedKernel contains `if`, `switch`, `for`, `while`, or any business logic, it must be moved to the appropriate Application layer.
