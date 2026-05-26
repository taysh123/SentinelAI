# SentinelAI — Development Roadmap

## Milestone Overview

```
Phase 0 → Phase 1 → Phase 2 → Phase 3 → Phase 4 → Phase 5 → Phase 6
  Arch     Found.   Ingestion  Detection  Realtime  Incidents  Harden
  Docs     +Auth    +Agents    Engine     +Dashboard +AI       +Polish
  (now)
```

---

## Phase 0 — Architecture & Documentation ✓

**Goal**: Complete architectural preparation before any application code is written.

**Deliverables**:
- [x] CLAUDE.md
- [x] docs/architecture.md
- [x] docs/bounded-contexts.md
- [x] docs/security-architecture.md
- [x] docs/detection-engine-design.md
- [x] docs/threat-scoring-design.md
- [x] docs/realtime-architecture.md
- [x] docs/development-workflow.md
- [x] docs/roadmap.md
- [x] docs/testing-strategy.md
- [x] docs/git-workflow.md
- [x] docs/deployment-strategy.md
- [x] docs/token-efficiency-rules.md
- [x] docs/proposals/folder-structure.md
- [x] docs/proposals/database-schema.md
- [x] docs/proposals/api-structure.md
- [x] docs/proposals/event-lifecycle.md
- [x] docs/proposals/module-ownership.md

**Acceptance criteria**: All 19 documentation files exist; architecture is reviewable end-to-end without reading source code.

---

## Phase 1 — Foundation (2–3 sessions)

**Goal**: Running infrastructure stack, working authentication, minimal frontend shell.

**Skills**: `writing-plans` → implement → `verification-before-completion`

**Backend**:
- [ ] Docker Compose: PostgreSQL + Redis + RabbitMQ + API + Frontend
- [ ] `SentinelAI.sln` with all project references and package structure
- [ ] `SentinelAI.SharedKernel` — interfaces, audit entry, claims helpers
- [ ] `SentinelAI.Api` — host, middleware (error handling, secure headers, rate limiting), health endpoints
- [ ] `Auth` module — User entity, login, JWT (RS256), refresh token, logout, `/auth/me`
- [ ] RBAC policies registered
- [ ] `audit_log` table + `IAuditLog` implementation

**Frontend**:
- [ ] Next.js project scaffolded with shadcn/ui, Tailwind, Framer Motion
- [ ] Auth layout: login page, JWT storage in memory, refresh token cookie
- [ ] Dashboard shell: sidebar navigation, top nav bar, status bar
- [ ] Protected route middleware (redirect to login if unauthenticated)

**Acceptance criteria**:
- `docker compose up` brings all services healthy
- `POST /auth/login` returns access token + sets refresh cookie
- `POST /auth/refresh` rotates tokens correctly
- JWT with wrong role returns 403 on protected endpoint
- Login page renders, successful login redirects to dashboard

---

## Phase 2 — Agent Ingestion (2 sessions)

**Goal**: Agents can register, submit events, and be monitored from the dashboard.

**Skills**: `subagent-driven-development` (backend/frontend parallel), `test-driven-development` (pipeline)

**Backend**:
- [ ] `Agents` module — Agent entity, registration, heartbeat, policy endpoint
- [ ] Enrollment token generation (admin API)
- [ ] `AgentOfflineDetectionJob` background service
- [ ] `Ingestion` module — NDJSON batch endpoint, HMAC validation
- [ ] `NormalizationConsumer` — normalize to internal schema, persist to `security_events`
- [ ] RabbitMQ exchange/queue setup (events.topic, events.normalize)
- [ ] DB migrations: agents table, security_events (partitioned)

**Frontend**:
- [ ] Agents list page: health grid, heartbeat status indicator, OS badge
- [ ] Agent detail page: last seen, policy version, event volume sparkline

**Acceptance criteria**:
- Agent registers with enrollment token → receives agent JWT
- Agent submits 100-event NDJSON batch → 202 Accepted → events in DB within 5 seconds
- Invalid HMAC → 401
- Missed heartbeats for >15min → agent marked offline → UI reflects status

---

## Phase 3 — Detection Engine MVP (2–3 sessions)

**Goal**: Working detection engine generating alerts from ingested events.

**Skills**: `brainstorming` before engine design, `test-driven-development` for each detector, `systematic-debugging` for queue issues

**Backend**:
- [ ] `Detection` module — DetectionRule entity, rule store, Redis window state
- [ ] `IDetector` interface + orchestrator
- [ ] `BruteForceDetector` (Tier 2) with tests
- [ ] `SuspiciousPowerShellDetector` (Tier 1) with tests
- [ ] `PortScanDetector` (Tier 2) with tests
- [ ] `SuspiciousProcessDetector` (Tier 1) with tests
- [ ] Detection rule CRUD API (admin only)
- [ ] Rule test runner: `POST /api/v1/rules/{id}/test`
- [ ] RabbitMQ: events.detect.tier1, events.detect.tier2 queues wired
- [ ] `Alerts` module (persistence only, no streaming yet) — alert INSERT, dedup check
- [ ] DB migrations: detection_rules, alerts tables

**Acceptance criteria**:
- Seeded brute force rule triggers alert when 6 auth_failure events arrive within 60s from same IP
- PowerShell detection triggers on base64-encoded command
- Alert persisted to DB with correct rule_id, agent_id, severity
- Duplicate alert within 5min → deduplicated_count incremented, no new row
- Rule test runner returns projected match count for historical events

---

## Phase 4 — Realtime Streaming + Dashboard (2 sessions)

**Goal**: SOC analysts see alerts in real-time; main dashboard is functional.

**Skills**: `ui-ux-pro-max` before every UI component, `subagent-driven-development` for frontend

**Backend**:
- [ ] SignalR `AlertHub` + authentication
- [ ] Redis backplane configured
- [ ] `AlertStreamConsumer` — dedup check → SignalR group routing
- [ ] `ThreatScoring` module — `CompositeScorer`, `MitreMapper`, `PrevalenceBaselineJob`
- [ ] `ThreatScoringConsumer` — compute and persist score after alert creation

**Frontend**:
- [ ] SignalR connection manager (`useAlertStream` hook)
- [ ] Alert Feed page: live alert list, severity badge, realtime updates
- [ ] Alert detail drawer: rule info, MITRE techniques, raw event links
- [ ] Alert status actions: acknowledge, assign, mark false positive
- [ ] SOC Overview dashboard:
  - Live event ticker (scrolling)
  - Active alert count by severity
  - Threat score distribution chart (Recharts)
  - Agent health summary grid
  - Recent alerts table

**Acceptance criteria**:
- Alert generated by detection engine appears in browser alert feed within 1 second
- Two API pods running → alert generated on Pod A → browser connected to Pod B receives it
- SOC overview loads without flicker; charts update on new alert data
- Alert severity badge color matches score band (critical=red, high=orange, medium=amber)

---

## Phase 5 — Incidents + AI Analysis (2 sessions)

**Goal**: Analysts can group alerts into incidents and trigger AI-powered analysis.

**Skills**: `claude-api` for AI integration

**Backend**:
- [ ] `Incidents` module — Incident entity, timeline, status lifecycle
- [ ] `IncidentCreated` event triggers `IncidentTimeline` entry (automated)
- [ ] `AiAnalysis` module — Claude API client with prompt caching + streaming
- [ ] `POST /incidents/{id}/analyze` — streams AI analysis back to browser via SSE
- [ ] MITRE technique aggregation across incident's linked alerts

**Frontend**:
- [ ] Incident Board page: Kanban columns (open, investigating, contained, resolved)
- [ ] Incident creation modal: select alerts to group, set severity, assign analyst
- [ ] Incident detail page:
  - Attack timeline (chronological alert sequence)
  - MITRE ATT&CK technique badges
  - AI analysis panel with streaming output
  - Evidence trail (linked alerts, events)
  - Timeline of analyst actions

**Acceptance criteria**:
- Create incident from 2 alerts → incident appears in board
- Trigger AI analysis → response streams to browser in real-time
- AI analysis includes: attack narrative, recommended actions, MITRE attribution
- Timeline updates automatically as analysts take actions

---

## Phase 6 — Hardening + Polish (1–2 sessions)

**Goal**: Security hardening, remaining detectors, log explorer, rules management page.

**Skills**: `security-review`, `verification-before-completion`, `code-review`

**Backend**:
- [ ] `ImpossibleTravelDetector` (Tier 3) with tests
- [ ] `PrivilegeEscalationDetector` (Tier 1) with tests
- [ ] `BurstAnomalyDetector` (Tier 3) with tests
- [ ] `MaliciousIpDetector` (Tier 1) with tests
- [ ] Full secure headers middleware
- [ ] Account lockout on failed logins
- [ ] ArchUnitNET tests (enforce dependency direction)
- [ ] Load test: verify 10K events/sec throughput

**Frontend**:
- [ ] Log Explorer page: time-range picker, event type filter, search, raw event drawer
- [ ] Detection Rules page: rule list, rule editor, test runner, false positive rate
- [ ] Audit Log page (admin only): immutable audit trail viewer
- [ ] Agent detail page enhancements: event volume history chart
- [ ] Connection status indicator (WebSocket/SSE/polling)
- [ ] Empty states, loading skeletons, error boundaries throughout

**Acceptance criteria**:
- `npm run security-review` (skill) passes with no critical findings
- All 8 detectors produce alerts in test scenario
- Load test: 10K events/sec sustained for 60 seconds without alert backlog growth
- Audit log captures all mutations tested in Phase 1–5 scenarios
- `dotnet test` — 100% of planned tests pass

---

## Post-MVP Roadmap (Future Phases)

| Feature | Context | Notes |
|---------|---------|-------|
| Elasticsearch integration | Ingestion, Logs | Replace PostgreSQL log queries |
| STIX/TAXII CTI feeds | ThreatIntelligence (new context) | Automated IoC ingestion |
| OpenTelemetry | All | Replace Serilog metrics with OTEL |
| Kubernetes manifests | Infra | Deploy each context as a Deployment |
| Ollama/local LLM | AiAnalysis | Swap Claude client for on-prem LLM |
| SOAR playbook integration | Alerts | Webhook-triggered on Critical alerts |
| Multi-tenant support | Auth, All | Separate tenant namespacing |
| Detection rule marketplace | Detection | Import community Sigma rules |
