# SentinelAI — Project Handoff v0.6.0 (Pre-Release)

**Date:** 2026-05-29  
**Branch:** `main`  
**Status:** Pre-release — uncommitted work present. Verification required before tag.

---

## 1. Architecture Overview

SentinelAI is a production-grade, AI-powered Security Operations Center (SOC) platform modeled
after CrowdStrike, Splunk, and Microsoft Sentinel.

### Stack

| Layer | Technology |
|---|---|
| Backend host | ASP.NET Core 10, modular monolith (`SentinelAI.Api`) |
| Modules | 8 bounded contexts under `src/SentinelAI.Modules/` |
| Database | PostgreSQL 16 (partitioned `security_events`) |
| Cache / State | Redis 7 (SignalR backplane + detection window state) |
| Queue | RabbitMQ 3.13 (topic + fanout exchanges) |
| Realtime | SignalR + Redis backplane (`AlertHub`) |
| Frontend | Next.js 15, TypeScript, shadcn/ui, TailwindCSS, Framer Motion |
| State | Zustand 5 (persist middleware for auth) |
| Charts | Recharts |
| Container | Docker + Docker Compose |

### Module Map

```
src/SentinelAI.Modules/
├── Auth/           — User, RefreshToken, JWT RS256, refresh rotation
├── Agents/         — Agent entity, HMAC authentication, heartbeat
├── Ingestion/      — RawEvent → NormalizedEvent, NDJSON batch endpoint
├── Detection/      — DetectionRule, IDetector, 4 built-in detectors, Redis window state
├── Alerts/         — Alert persistence, AlertDto, AlertStreamConsumer → SignalR
├── ThreatScoring/  — CompositeScorer, MitreMapper, ThreatScoringConsumer
├── Incidents/      — SCAFFOLD ONLY (empty — Phase 5C)
└── AiAnalysis/     — Platform settings, IAiAnalysisService, MockAiAnalysisService
```

### API Surface (live endpoints)

| Method | Path | Auth | Purpose |
|---|---|---|---|
| POST | `/api/v1/auth/login` | None | Login, returns JWT + refresh token |
| POST | `/api/v1/auth/refresh` | None | Rotate refresh token |
| POST | `/api/v1/auth/logout` | Bearer | Revoke refresh token |
| GET | `/api/v1/auth/me` | Bearer | Current user profile |
| GET | `/api/v1/alerts` | Viewer | Paginated alert list |
| GET | `/api/v1/alerts/summary` | Viewer | Count by status |
| GET | `/api/v1/alerts/{id}` | Viewer | Single alert + AI explanation (if AI ON) |
| PATCH | `/api/v1/alerts/{id}/status` | Analyst | Update alert status |
| GET | `/api/v1/settings/platform` | Bearer | AI mode status |
| PATCH | `/api/v1/settings/platform` | Admin | Toggle AI mode |
| POST | `/api/v1/agents/{agentId}/events` | AgentHmac | Ingest NDJSON events |
| WS | `/hubs/alerts` | Bearer | SignalR real-time alert stream |
| GET | `/health` | None | Health check |

### Frontend Routes (live)

| Route | Page |
|---|---|
| `/login` | Login form |
| `/dashboard` | SOC Overview — live alert feed, metrics |
| `/alerts` | Alert list — filterable, expandable rows with AI panel |
| `/settings` | Platform settings — AI mode toggle |
| `/incidents` | Sidebar link only — no page (Phase 5C) |

### Key Infra Files

- `docker-compose.yml` — 5 services: postgres, redis, rabbitmq, api (profile: app), frontend (profile: app)
- `.env` — secrets (never committed); dev passwords are `changeme_dev`
- `infra/postgres/init.sql` — full schema + MITRE seed + dev user + dev agent + detection rules + platform_settings
- `src/SentinelAI.Api/Properties/launchSettings.json` — dev port: **5004**

---

## 2. Completed Phases

| Phase | Description | Commit |
|---|---|---|
| 0 | Architecture & 19 documentation files | `c768349` |
| 1A | Docker Compose, SharedKernel, API host, middleware | `1ac4b4c` |
| 1B | Auth module (JWT RS256, refresh rotation, RBAC) | `05940f8` |
| 2 | Agent HMAC auth + event ingestion pipeline (NDJSON → RabbitMQ → normalize → persist) | `a10e484` |
| 3 | Detection engine (4 detectors) + threat scoring + alert persistence | `c1a9e5c` |
| 4 | Realtime streaming (SignalR + Redis backplane) + SOC dashboard frontend | `04583c1` |
| 4-fix | Aligned dev passwords; fixed port conflict; stabilized auth + realtime pipeline | `27769a0`, `309623b` |
| **5A** | **AI mode toggle (mock provider) — uncommitted, see §4** | _pending commit_ |

---

## 3. Version Status

| Item | Value |
|---|---|
| Target version | `v0.6.0` |
| Branch | `main` |
| Last committed phase | Phase 4 + stabilisation fixes (`309623b`) |
| Uncommitted work | Phase 5A — 14 files changed (see §4) |
| Git tag | **Not yet created** — create after verification |

---

## 4. All Work Since `309623b` (uncommitted Phase 5A)

The following 14 files have been modified or created since the last commit and are **not yet staged**:

### Backend — New files (all in `AiAnalysis` module)

| File | Purpose |
|---|---|
| `src/SentinelAI.Modules/AiAnalysis/AiAnalysis.Application/DTOs/AlertAnalysisContext.cs` | Input context for AI enrichment calls |
| `src/SentinelAI.Modules/AiAnalysis/AiAnalysis.Application/DTOs/AlertExplanationDto.cs` | AI explanation shape (`Summary`, `NextSteps`, `MitreSummary`) |
| `src/SentinelAI.Modules/AiAnalysis/AiAnalysis.Application/DTOs/PlatformSettingsDto.cs` | API response for settings endpoint |
| `src/SentinelAI.Modules/AiAnalysis/AiAnalysis.Application/Repositories/IPlatformSettingsRepository.cs` | DB read/write contract |
| `src/SentinelAI.Modules/AiAnalysis/AiAnalysis.Application/Services/IAiAnalysisService.cs` | Enrichment service contract |
| `src/SentinelAI.Modules/AiAnalysis/AiAnalysis.Application/Services/IAiModeService.cs` | Toggle service contract |
| `src/SentinelAI.Modules/AiAnalysis/AiAnalysis.Infrastructure/Persistence/PlatformSettingRecord.cs` | EF Core entity (singleton UUID `00000000-...-0001`) |
| `src/SentinelAI.Modules/AiAnalysis/AiAnalysis.Infrastructure/Persistence/AiAnalysisDbContext.cs` | EF Core DbContext for `platform_settings` |
| `src/SentinelAI.Modules/AiAnalysis/AiAnalysis.Infrastructure/Persistence/AiAnalysisDesignTimeDbContextFactory.cs` | Design-time factory for `dotnet ef` |
| `src/SentinelAI.Modules/AiAnalysis/AiAnalysis.Infrastructure/Repositories/PlatformSettingsRepository.cs` | Postgres implementation (upsert pattern) |
| `src/SentinelAI.Modules/AiAnalysis/AiAnalysis.Infrastructure/Services/AiModeService.cs` | Toggle service (reads DB, no Redis cache in 5A) |
| `src/SentinelAI.Modules/AiAnalysis/AiAnalysis.Infrastructure/Services/MockAiAnalysisService.cs` | Template-based AI responses — no HTTP calls, no API key |
| `src/SentinelAI.Modules/AiAnalysis/AiAnalysis.Infrastructure/ServiceExtensions.cs` | DI registrations for infrastructure layer |
| `src/SentinelAI.Api/Controllers/Settings/SettingsController.cs` | `GET/PATCH /api/v1/settings/platform` |

### Backend — Modified files

| File | Change |
|---|---|
| `src/SentinelAI.Modules/AiAnalysis/AiAnalysis.Application/ServiceExtensions.cs` | Comment added (stub remains) |
| `src/SentinelAI.Modules/AiAnalysis/AiAnalysis.Infrastructure/AiAnalysis.Infrastructure.csproj` | Added EF Core + Npgsql packages |
| `src/SentinelAI.Modules/Alerts/Alerts.Application/DTOs/AlertDto.cs` | Added `AiExplanation?` + `AiNextSteps?` trailing params |
| `src/SentinelAI.Api/Controllers/Alerts/AlertsController.cs` | `GetAlert` calls `IAiAnalysisService.ExplainAlertAsync` on single-fetch |
| `src/SentinelAI.Api/Program.cs` | Registers `AddAiAnalysisModule()` + `AddAiAnalysisInfrastructure()` |
| `src/SentinelAI.Api/SentinelAI.Api.csproj` | References `AiAnalysis.Infrastructure`; added `Microsoft.EntityFrameworkCore.Design` for `dotnet ef` |
| `infra/postgres/init.sql` | Replaced `BOOLEAN PRIMARY KEY` table with correct `UUID PRIMARY KEY` schema |

### EF Core Migration (generated + applied)

| Item | Value |
|---|---|
| Migration name | `CreatePlatformSettings` |
| File | `AiAnalysis.Infrastructure/Migrations/20260529020612_CreatePlatformSettings.cs` |
| Status | **Applied to running database** (last session) |
| `__EFMigrationsHistory` | Contains one row for this migration |

### Frontend — New files

| File | Purpose |
|---|---|
| `frontend/src/types/settings.ts` | `PlatformSettings` TypeScript type |
| `frontend/src/lib/api/settings.ts` | `settingsApi.getPlatform()` / `patchPlatform()` |
| `frontend/src/lib/stores/settingsStore.ts` | Zustand store for AI mode (not persisted) |
| `frontend/src/components/providers/SettingsProvider.tsx` | Fetches settings on dashboard mount |
| `frontend/src/components/ai/AiModeToggle.tsx` | Toggle switch + role guard (admin-only write) |
| `frontend/src/components/ai/AlertAiPanel.tsx` | Expandable AI explanation panel inside AlertRow |
| `frontend/src/app/(dashboard)/settings/page.tsx` | `/settings` route (was sidebar stub) |

### Frontend — Modified files

| File | Change |
|---|---|
| `frontend/src/types/alert.ts` | Added `aiExplanation?` + `aiNextSteps?` optional fields |
| `frontend/src/lib/api/alerts.ts` | Added `getById(id)` for AI-enriched single-alert fetch |
| `frontend/src/components/alerts/AlertRow.tsx` | Made rows expandable; lazy-fetches AI panel on first expand |
| `frontend/src/components/layout/TopNav.tsx` | Shows pulsing "AI" badge when AI mode is ON |
| `frontend/src/app/(dashboard)/layout.tsx` | Wrapped with `AuthGuard` → `SettingsProvider` → `AlertHubProvider` |
| `frontend/src/lib/stores/authStore.ts` | Added `_hasHydrated` + `onRehydrateStorage` (hydration fix) |
| `frontend/src/components/providers/AuthGuard.tsx` | Gates redirect on `_hasHydrated` (hydration fix) |

---

## 5. Open Tasks

### Phase 5B — Real Claude API Integration (next after verification)

- [ ] Add `Anthropic.SDK` NuGet to `AiAnalysis.Infrastructure.csproj`
- [ ] Create `ClaudeAiAnalysisService.cs` implementing `IAiAnalysisService`
  - System prompt: ~1200 tokens (qualifies for prompt caching)
  - User prompt: per-alert fields
  - Parse JSON block from response → `AlertExplanationDto`
  - Graceful degradation: any error → return `null`, log warning
- [ ] Add Redis explanation cache (`alert:ai:{alertId}` TTL 1hr)
- [ ] Add Redis platform settings cache (`platform:ai_mode` TTL 5min) in `AiModeService`
- [ ] Set `Claude__ApiKey` in user-secrets: `dotnet user-secrets set "Claude:ApiKey" "<key>"`
- [ ] Wire `Claude__ApiKey` into `ClaudeAiAnalysisService` via `IOptions<ClaudeOptions>`
- [ ] Replace `MockAiAnalysisService` → `ClaudeAiAnalysisService` in `ServiceExtensions.cs` (one line)
- [ ] Test with real API: verify streaming explanation appears in alert detail panel

### Phase 5C — Incidents Module

- [ ] Build `Incidents` domain: `Incident` entity, `IncidentTimeline`, `IncidentStatus` enum
- [ ] `incidents` and `incident_timeline` tables (EF Core migration)
- [ ] REST API: `GET/POST /api/v1/incidents`, `PATCH /api/v1/incidents/{id}/status`
- [ ] `POST /api/v1/incidents/{id}/analyze` — Server-Sent Events, streams Claude analysis
- [ ] Frontend: Incident Board page (Kanban), incident detail, timeline viewer
- [ ] `AnalysisCompleted` integration event → update `incidents.ai_analysis` column

### Phase 6 — Hardening

- [ ] Additional detectors: `ImpossibleTravelDetector`, `BurstAnomalyDetector`, `MaliciousIpDetector`
- [ ] Full secure headers middleware
- [ ] Account lockout on failed logins (schema column `failed_logins`/`locked_until` already exists)
- [ ] Log Explorer page, Detection Rules management page, Audit Log page (admin)
- [ ] Agent list/detail pages (stubs in sidebar)
- [ ] ArchUnitNET tests enforcing dependency direction
- [ ] Load test: 10K events/sec

### Known Unfinished Stubs

| Location | Notes |
|---|---|
| `frontend` sidebar: `/agents`, `/logs`, `/rules` | No pages exist — routes 404 |
| `frontend` sidebar: `/incidents` | No page exists (Phase 5C) |
| `src/SentinelAI.Modules/Incidents/` | Both Application and Infrastructure are empty scaffolds |
| `SentinelAI.SharedKernel/Audit/IAuditLog.cs` | `NoOpAuditLog` registered — audit entries not persisted |
| `GET /api/v1/auth/refresh` | Token rotation works but no auto-refresh on expiry in frontend |
| Alerts — `ThreatScore` field | Scoring consumer runs but `ThreatScore` on `alert_detail` may be null if consumer missed |

---

## 6. Known Issues

### Bug: Stale bcrypt hash in `init.sql`

The seeded admin password hash `$2a$12$LQv3c1yqBWVHxkd0LHAkCOYz6TtxMQJqh...` in `init.sql` does
not match `SentinelAdmin123!`. On a fresh container start, login will fail with 401.

**Workaround (existing running DB):** Already fixed via pgcrypto in the last session.

**Permanent fix needed:** Regenerate the bcrypt hash and update `init.sql` before any fresh
container is distributed. The fix-admin-password.sql script at
`infra/postgres/fix-admin-password.sql` can be run manually.

### Warning: EF Core Tools version mismatch

`dotnet ef` reports:
> The Entity Framework tools version '8.0.16' is older than that of the runtime '9.0.4'.

This is a dev tooling warning only — migrations generate and apply correctly. To silence it:
```
dotnet tool update --global dotnet-ef
```

### Observation: `__EFMigrationsHistory` created at runtime

The `AiAnalysis` DbContext is the first module to use EF Core migrations. All other modules
(Auth, Detection, Alerts, etc.) use raw SQL via `init.sql` with no migration tracking. The
`__EFMigrationsHistory` table was created by the Phase 5A `database update` command.

---

## 7. Exact Next Steps When Resuming

### Step 1 — Commit Phase 5A work

```powershell
cd C:\Projects\SentinelAI

git add -A
git commit -m "feat: Phase 5A — AI mode toggle with mock provider"
```

### Step 2 — Start infrastructure

```powershell
docker compose up -d
# Wait ~20s for all services healthy
docker compose ps
```

### Step 3 — Apply EF Core migration (if DB was reset)

Only needed if the Postgres volume was destroyed or a fresh container was started:

```powershell
dotnet ef database update `
  --project src/SentinelAI.Modules/AiAnalysis/AiAnalysis.Infrastructure `
  --startup-project src/SentinelAI.Api
```

### Step 4 — Start the API

```powershell
cd src/SentinelAI.Api
dotnet run --launch-profile http
# Listens on http://localhost:5004
```

### Step 5 — Start the frontend

```powershell
cd C:\Projects\SentinelAI\frontend
npm run dev
# Listens on http://localhost:3000
# NEXT_PUBLIC_API_URL=http://localhost:5004 is in frontend/.env.local
```

### Step 6 — Fix admin password (if fresh container)

```powershell
docker exec sentinelai-postgres psql -U sentinel -d sentinelai `
  -c "UPDATE users SET password_hash = crypt('SentinelAdmin123!', gen_salt('bf', 12)) WHERE email = 'admin@sentinelai.local';"
```

---

## 8. Manual Verification Before Commit / Tag / Release

Run all of these before creating the `v0.6.0` tag. Each must pass cleanly.

### 8.1 Backend build

```powershell
cd C:\Projects\SentinelAI\src\SentinelAI.Api
dotnet build --no-incremental
# Expected: Build succeeded — 1 Warning, 0 Errors
```

The one expected warning is a pre-existing CA2024 on `EventIngestionController.cs:27` — not
introduced by Phase 5A work.

### 8.2 Frontend build

```powershell
cd C:\Projects\SentinelAI\frontend
npx tsc --noEmit   # Expected: no output (zero errors)
npm run build      # Expected: all 6 routes compile, no errors
```

### 8.3 Login flow

1. Open `http://localhost:3000` — should redirect to `/login`
2. Login with `admin@sentinelai.local` / `SentinelAdmin123!`
3. Should land on `/dashboard` — connection status turns green "Live"

### 8.4 Auth hydration fix (regression test)

1. Login successfully
2. Press F5 / hard refresh the browser on `/dashboard`
3. **Expected:** stays on `/dashboard`, does not redirect to `/login`
4. Open a new tab to `http://localhost:3000/dashboard`
5. **Expected:** stays on `/dashboard`

### 8.5 Settings API

```powershell
# Login and get token (or use browser DevTools network tab)
# GET settings
Invoke-WebRequest -Uri "http://localhost:5004/api/v1/settings/platform" `
  -Headers @{ Authorization = "Bearer <token>" } -UseBasicParsing |
  Select-Object -ExpandProperty Content
# Expected: {"aiModeEnabled":false}

# PATCH to enable
# Expected: {"aiModeEnabled":true}
```

### 8.6 Settings page UI

1. Navigate to `http://localhost:3000/settings`
2. Toggle should show "AI mode is OFF"
3. Click toggle → shows "AI mode is ON"
4. "AI" pulsing badge appears in TopNav
5. Refresh page — toggle remains ON (DB persisted, fetched fresh)

### 8.7 AI panel in alert detail (requires alerts in DB)

1. Run the attack simulation:
   ```powershell
   cd C:\Projects\SentinelAI
   .\scripts\Invoke-AttackSimulation.ps1
   ```
2. Navigate to `/alerts` — alerts appear in the live feed
3. Click any alert row — row expands, shows description and MITRE badges
4. With AI mode **OFF** — no AI panel visible
5. Enable AI mode in `/settings`
6. Click an alert row — after skeleton loads, AI panel appears with explanation + numbered steps

### 8.8 Attack simulation regression (core pipeline must be unaffected)

```powershell
.\scripts\Invoke-AttackSimulation.ps1
# Expected: 4 × [OK] → HTTP 202
# API logs must show: HMAC authenticated, events ingested, detection triggered, alerts generated
```

### 8.9 Database verification

```powershell
docker exec sentinelai-postgres psql -U sentinel -d sentinelai -c "
  SELECT COUNT(*) FROM alerts;
  SELECT id, ai_mode_enabled, updated_by FROM platform_settings;"
```

### 8.10 EF migration history

```powershell
docker exec sentinelai-postgres psql -U sentinel -d sentinelai -c "
  SELECT * FROM \"__EFMigrationsHistory\";"
# Expected: 1 row — 20260529020612_CreatePlatformSettings
```

---

## 9. Recommended Next Phase After Verification

**Phase 5B — Real Claude API Integration**

This is the immediate next step after `v0.6.0` is tagged. The mock provider makes the full UI
flow testable without a Claude API key. Phase 5B swaps the mock for the real provider.

Estimated scope: 1 session.

Entry point:
- `src/SentinelAI.Modules/AiAnalysis/AiAnalysis.Infrastructure/Services/MockAiAnalysisService.cs`
  → duplicate to `ClaudeAiAnalysisService.cs`, replace template logic with Anthropic SDK call
- DI swap: one line in `AiAnalysis.Infrastructure/ServiceExtensions.cs`

Key decisions to make at Phase 5B start:
1. **Prompt caching** — system prompt must exceed 1024 tokens to qualify; draft SOC analyst
   context at minimum 1200 tokens.
2. **Streaming vs. batch** — alert explanation fits well in a single non-streaming call (<200
   token response). SSE streaming is more valuable for incident analysis (Phase 5C).
3. **Redis cache key** — `alert:ai:{alertId}` TTL 1hr recommended; cache should be
   invalidated if the alert's status changes.

---

## 10. Developer Environment Start Commands

### Full fresh start (Docker Desktop running)

```powershell
# 1. Start infra
cd C:\Projects\SentinelAI
docker compose up -d

# 2. (First time or after volume reset) Fix admin password
docker exec sentinelai-postgres psql -U sentinel -d sentinelai `
  -c "UPDATE users SET password_hash = crypt('SentinelAdmin123!', gen_salt('bf', 12)) WHERE email = 'admin@sentinelai.local';"

# 3. (First time or after volume reset) Apply EF Core migration
dotnet ef database update `
  --project src/SentinelAI.Modules/AiAnalysis/AiAnalysis.Infrastructure `
  --startup-project src/SentinelAI.Api

# 4. Seed detection rules if container is fresh (already in init.sql — automatic)
# Manual fallback if needed:
docker exec sentinelai-postgres psql -U sentinel -d sentinelai -c "
  INSERT INTO detection_rules (id,name,description,rule_logic,mitre_techniques,severity,category,tier,status,false_positive_rate)
  VALUES
    ('10000000-0000-0000-0000-000000000001','Brute Force Login','','{\"window_seconds\":60,\"threshold\":5,\"group_by\":\"source_ip\"}'::jsonb,ARRAY['T1110.001'],70,'credential_access',2,'active',0.05),
    ('10000000-0000-0000-0000-000000000002','Suspicious PowerShell','','{\"patterns\":[\"EncodedCommand\",\"IEX\",\"DownloadString\",\"ExecutionPolicy Bypass\"]}'::jsonb,ARRAY['T1059.001'],75,'execution',1,'active',0.10),
    ('10000000-0000-0000-0000-000000000003','Port Scan Detection','','{\"window_seconds\":60,\"threshold\":20,\"group_by\":\"source_ip\"}'::jsonb,ARRAY['T1046'],65,'discovery',2,'active',0.08),
    ('10000000-0000-0000-0000-000000000004','Privilege Escalation','','{}'::jsonb,ARRAY['T1548'],80,'privilege_escalation',1,'active',0.05)
  ON CONFLICT (id) DO NOTHING;"

# 5. Set JWT keys (only needed once per machine)
cd src/SentinelAI.Api
dotnet user-secrets list  # check if Jwt:PrivateKeyBase64 and Jwt:PublicKeyBase64 are set

# 6. Start API
dotnet run --launch-profile http   # port 5004

# 7. In a separate terminal — start frontend
cd C:\Projects\SentinelAI\frontend
npm run dev                        # port 3000
```

### Subsequent starts (infra already running, secrets already set)

```powershell
# Terminal 1
cd C:\Projects\SentinelAI\src\SentinelAI.Api
dotnet run --launch-profile http

# Terminal 2
cd C:\Projects\SentinelAI\frontend
npm run dev
```

### Run attack simulation

```powershell
cd C:\Projects\SentinelAI
.\scripts\Invoke-AttackSimulation.ps1
# Optional: -Verbose to see body size and HMAC per request
```

### Generate new EF Core migration (future phases)

```powershell
cd C:\Projects\SentinelAI
dotnet ef migrations add <MigrationName> `
  --project src/SentinelAI.Modules/AiAnalysis/AiAnalysis.Infrastructure `
  --startup-project src/SentinelAI.Api
```

### Dev credentials

| Resource | Value |
|---|---|
| Admin login | `admin@sentinelai.local` / `SentinelAdmin123!` |
| Postgres | `Host=localhost;Port=5433;Database=sentinelai;Username=sentinel;Password=changeme_dev` |
| Redis | `localhost:6379,password=changeme_dev` |
| RabbitMQ | `amqp://sentinel:changeme_dev@localhost:5672` |
| RabbitMQ UI | `http://localhost:15672` (user: `sentinel`, pass: `changeme_dev`) |
| API port | `http://localhost:5004` |
| Frontend port | `http://localhost:3000` |
| Dev agent ID | `deadbeef-dead-beef-dead-beefdeadbeef` |
| Dev agent secret | `dev-agent-hmac-secret-change-in-production` |

---

## Appendix: Free vs Paid Mode

| Feature | Free (AI OFF) | Paid (AI ON) |
|---|---|---|
| Ingestion, detection, scoring, alerts | Full | Full — unchanged |
| Real-time SignalR stream | Full | Full — AI fields NOT in stream |
| Alert list view | All fields | Same — no AI on list |
| Alert detail (expand row) | Description + MITRE | + AI explanation + numbered next steps |
| `/settings` page toggle | Visible, read-only for non-admins | Admin enables |
| Claude API cost | $0 | $0 in 5A (mock); metered in 5B |
| Default state | OFF | Admin opt-in |

The `platform_settings` table enforces server-side control. Flipping `ai_mode_enabled` in the
browser store without a successful `PATCH` to the API has no effect — the backend guard
(`IAiModeService.IsEnabledAsync`) is the authoritative source.
