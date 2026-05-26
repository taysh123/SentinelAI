# SentinelAI — Module Ownership Definitions

## Purpose

This document defines clear ownership for every table, queue, Redis key pattern, API route, service class, and SignalR hub in SentinelAI. When making changes, consult this document to identify which bounded context owns the target resource and read only that context's files.

---

## Database Table Ownership

| Table | Owner | Notes |
|-------|-------|-------|
| `agents` | **Agents** | Only Agents module writes; Ingestion reads for validation |
| `security_events` | **Ingestion** | Insert by Ingestion; SELECT by Detection (read-only), Log Explorer |
| `detection_rules` | **Detection** | CRUD by Detection; cache maintained in Redis |
| `alerts` | **Alerts** | Insert by Alerts (consume from Detection queue); UPDATE by Alerts and ThreatScoring |
| `incidents` | **Incidents** | Full ownership |
| `incident_timeline` | **Incidents** | Full ownership |
| `users` | **Auth** | Full ownership |
| `refresh_tokens` | **Auth** | Full ownership |
| `enrollment_tokens` | **Agents** | Created by Agents module at admin request |
| `audit_log` | **SharedKernel** | IAuditLog written by all modules; read by Audit API endpoint (Auth context) |
| `mitre_techniques` | **ThreatScoring** | Seeded reference data; read by Detection and ThreatScoring |

---

## RabbitMQ Queue Ownership

| Queue | Producer | Consumer | Owner |
|-------|----------|----------|-------|
| `events.normalize` | Ingestion API | NormalizationConsumer | **Ingestion** |
| `events.detect.tier1` | NormalizationConsumer | Tier1EventConsumer | **Detection** |
| `events.detect.tier2` | NormalizationConsumer | Tier2EventConsumer | **Detection** |
| `alerts.persist` | DetectionOrchestrator | AlertPersistConsumer | **Alerts** |
| `alerts.score` | DetectionOrchestrator | ThreatScoringConsumer | **ThreatScoring** |
| `alerts.stream` | DetectionOrchestrator | AlertStreamConsumer | **Alerts** |
| `commands.{agentId}` | Admin API | Agent (external) | **Agents** |

---

## Redis Key Ownership

| Key Pattern | Owner | TTL |
|------------|-------|-----|
| `alert:dedup:stream:{fingerprint}` | **Alerts** | 5 min |
| `detection:window:{agentId}:{type}:{value}:{bucket}` | **Detection** | window × 2 |
| `detection:portscan:{agentId}:{ip}:{bucket}` | **Detection** | 5 min |
| `rules:active:tier{N}` | **Detection** | None (explicit invalidation) |
| `agent:heartbeat:{agentId}` | **Agents** | 15 min |
| `auth:jti:blacklist:{jti}` | **Auth** | Token remaining lifetime |
| `auth:lockout:{userId}` | **Auth** | 15 min |
| `scoring:baseline:{technique}:{env}` | **ThreatScoring** | 25 hours |
| `sentinelai:*` | **Alerts** (SignalR backplane) | Managed by SignalR provider |

---

## API Route Ownership

| Route Pattern | Owner | Controller |
|--------------|-------|-----------|
| `POST /api/v1/auth/*` | **Auth** | AuthController |
| `GET /api/v1/auth/me` | **Auth** | AuthController |
| `POST /api/v1/agents/register` | **Agents** | AgentsController |
| `POST /api/v1/agents/{id}/heartbeat` | **Agents** | AgentsController |
| `GET /api/v1/agents/{id}/policy` | **Agents** | AgentsController |
| `GET,PATCH /api/v1/agents/{id}/status` | **Agents** | AgentsController |
| `POST /api/v1/agents/{id}/events` | **Ingestion** | EventsController |
| `GET /api/v1/events` | **Ingestion** | EventsController (read-only) |
| `GET /api/v1/alerts*` | **Alerts** | AlertsController |
| `PATCH /api/v1/alerts/{id}/*` | **Alerts** | AlertsController |
| `GET /api/v1/incidents*` | **Incidents** | IncidentsController |
| `POST /api/v1/incidents` | **Incidents** | IncidentsController |
| `PATCH /api/v1/incidents/{id}/*` | **Incidents** | IncidentsController |
| `POST /api/v1/incidents/{id}/analyze` | **AiAnalysis** | IncidentsController (delegates) |
| `GET,POST,PUT,PATCH,DELETE /api/v1/rules*` | **Detection** | DetectionRulesController |
| `GET /api/v1/audit` | **Auth** | AuditController |

---

## SignalR Hub Ownership

| Hub | Owner | Purpose |
|-----|-------|---------|
| `AlertHub` | **Alerts** | Alert streaming to analyst browsers |
| `AgentCommandHub` | **Agents** | Agent status, platform-to-agent commands |

---

## Service Class Ownership

| Service / Class | Owner | Responsibility |
|----------------|-------|---------------|
| `JwtTokenService` | **Auth** | JWT generation, validation, refresh |
| `AgentOfflineDetectionJob` | **Agents** | Background job: mark agents offline |
| `EventBatchProcessor` | **Ingestion** | Parse NDJSON batch, enqueue to RabbitMQ |
| `NormalizationConsumer` | **Ingestion** | Normalize event schema, enrich, persist |
| `EventNormalizationPipeline` | **Ingestion** | Pipeline steps: normalize → enrich → fingerprint |
| `DetectionOrchestrator` | **Detection** | Route events to detectors, publish AlertGenerated |
| `RuleCache` | **Detection** | Redis-backed active rule cache |
| `RuleConditionEvaluator` | **Detection** | Evaluate rule DSL conditions against event fields |
| `BruteForceDetector` | **Detection** | Tier 2 detector |
| `SuspiciousPowerShellDetector` | **Detection** | Tier 1 detector |
| `PortScanDetector` | **Detection** | Tier 2 detector |
| `ImpossibleTravelDetector` | **Detection** | Tier 3 detector |
| `PrivilegeEscalationDetector` | **Detection** | Tier 1 detector |
| `SuspiciousProcessDetector` | **Detection** | Tier 1 detector |
| `BurstAnomalyDetector` | **Detection** | Tier 3 detector |
| `MaliciousIpDetector` | **Detection** | Tier 1 detector |
| `AlertPersistConsumer` | **Alerts** | Write alert to DB, check dedup |
| `AlertStreamConsumer` | **Alerts** | Route alert to SignalR hub groups |
| `AlertDeduplicator` | **Alerts** | Redis fingerprint cache check/set |
| `AlertHubDispatcher` | **Alerts** | Wraps `IHubContext<AlertHub>` for DI |
| `ThreatScoringConsumer` | **ThreatScoring** | Compute and persist composite score |
| `CompositeScorer` | **ThreatScoring** | Score formula implementation |
| `MitreMapper` | **ThreatScoring** | Technique → detectability factor lookup |
| `PrevalenceCache` | **ThreatScoring** | Redis prevalence baseline read |
| `PrevalenceBaselineJob` | **ThreatScoring** | Daily job: compute and cache baselines |
| `IncidentAnalysisService` | **AiAnalysis** | Build prompt, call Claude API, stream response |
| `ClaudeApiClient` | **AiAnalysis** | Anthropic SDK wrapper with prompt caching |

---

## Frontend Component Ownership

| Component | Page | Notes |
|-----------|------|-------|
| `AlertFeed` | `/alerts` | Real-time alert list via `useAlertStream` |
| `AlertCard` | `/alerts` | Single alert row with severity badge |
| `AlertDetailDrawer` | `/alerts` | Slide-out detail panel |
| `SeverityBadge` | shared | Color-coded severity indicator |
| `LiveEventTicker` | `/dashboard` | Scrolling real-time event stream |
| `ThreatHeatmap` | `/dashboard` | Agent × severity heatmap (Recharts) |
| `MetricsSummaryBar` | `/dashboard` | Active alerts, open incidents, agent health counts |
| `RecentAlertsTable` | `/dashboard` | Last N alerts summary |
| `IncidentBoard` | `/incidents` | Kanban status columns |
| `IncidentCard` | `/incidents` | Single incident summary card |
| `IncidentTimeline` | `/incidents/[id]` | Chronological event sequence |
| `AiAnalysisPanel` | `/incidents/[id]` | Streaming Claude analysis output |
| `AgentHealthGrid` | `/agents` | Status grid with OS/version info |
| `SeverityDistributionChart` | `/dashboard` | Donut chart of alert severity bands |
| `ThreatTrendChart` | `/dashboard` | Line chart of alert volume over time |
| `Sidebar` | layout | Navigation to all pages |
| `TopNav` | layout | User menu, search, notifications |
| `StatusBar` | layout | SignalR connection indicator, UTC clock |

---

## Ownership Conflict Resolution

If a change touches resources owned by more than one bounded context:

1. **Read the contract first**: consult `docs/proposals/api-structure.md` and `docs/proposals/event-lifecycle.md`
2. **Prefer integration events**: if Context A needs data from Context B, publish an event from B and consume in A — do not import B's entities into A
3. **DTOs at boundaries**: return a DTO from Context B's query handler; Context A's consumer maps it to its own representation
4. **Escalate in documentation**: if ownership is genuinely ambiguous, update this file before proceeding
