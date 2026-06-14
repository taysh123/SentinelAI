# SentinelAI — Technical Interviewer Walkthrough

A deep-dive for an engineer. Optimized for "show me the design decisions and trade-offs."

## 1. System shape (2 min)
- **Modular monolith**, 8 bounded contexts (`src/SentinelAI.Modules/`): Auth, Agents, Ingestion,
  Detection, Alerts, Incidents, ThreatScoring, AiAnalysis. Each context = Domain / Application /
  Infrastructure projects; **no cross-context domain imports** — they talk via RabbitMQ integration
  events or DTOs.
- **Why monolith-first:** one deployable, fast iteration, strict boundaries so contexts can be
  extracted into services later without a rewrite. Show `docs/architecture.md`.

## 2. The event pipeline (3 min)
Trace one event end-to-end:
1. Agent → `POST /api/v1/agents/{id}/events` (NDJSON), authenticated with an `X-Agent-HMAC` header
   (HMAC-SHA256) — a custom `AuthenticationHandler`.
2. **Ingestion** validates + normalizes → publishes to RabbitMQ (MassTransit topic exchange).
3. **Detection** consumes `events.detect`; four `IDetector` implementations evaluate over **Redis**
   window state (e.g. brute force = N failures / 60s / source IP).
4. **ThreatScoring** computes a composite score + MITRE ATT&CK mapping.
5. **Alerts** persists (dedup by fingerprint) and a consumer pushes to **SignalR** (`AlertHub`).
- **Trade-off discussed:** queue-based ingestion keeps the HTTP path fast and decouples stages;
  retries/intervals are configured per receive endpoint (`Program.cs`).

## 3. Realtime (2 min)
- SignalR with a **Redis backplane** (`AddStackExchangeRedis`) so multiple API instances share
  connections. JWT is passed via query string for the WebSocket and re-attached in
  `OnMessageReceived` (hubs can't use the `Authorization` header).
- Two hubs: `AlertHub` (severity groups) and `IncidentHub`. The frontend seeds from REST on connect,
  then live-updates — so the console isn't blank on load.

## 4. Auth & security (2 min)
- **RS256 JWT** (`JwtTokenService`) — 15-min access tokens; refresh tokens are **one-time, rotated,
  stored as SHA-256 hashes**, with a token **family id** for reuse detection.
- **Google sign-in** (`/api/v1/auth/google`): verifies the Google **ID token** with the official
  `Google.Apis.Auth` (audience = configured Client ID), then upserts a local user and issues *our*
  JWTs — signup + login in one path. No client secret in the browser; no platform-owned keys.
- RBAC policies (`RequireViewer/Analyst/Admin`), rate limiting **before** JWT validation, RS256 keys
  from env only.

## 5. AI design (1 min)
- `IAiAnalysisService` seam selected by an `AiAnalysis:Provider` config switch. The shipped provider
  is a **deterministic mock** (free, no key) producing a 5-section result. A user-keyed Claude/OpenAI
  provider implements the same interface — **zero frontend change**. AI is server-enforced via
  `platform_settings`; off by default.

## 6. Incidents (1 min)
- Domain entity with behavior (`ChangeStatus`/`Assign`/`LinkAlerts`/`SyncFromAlerts`); EF Core maps
  to existing tables. **Notes and every action are append-only `incident_timeline` rows** = one
  audit trail. Severity/MITRE derived from linked alerts. Mutations broadcast via `IncidentHub`.
- **Bug found & fixed live:** EF didn't know the `incident_timeline → incidents` FK, so it inserted
  the child first → declared the relationship so EF orders inserts correctly.

## 7. Quality & ops (1 min)
- **103 unit tests** (xUnit + NSubstitute + FluentAssertions) — detectors, scoring, auth, Google
  sign-in, AI mock, incident service. EF mapping verified at runtime against real Postgres.
- One-command Docker startup (`scripts/start.ps1`): generates `.env` + RS256 keys, waits for health,
  opens the browser. Release packaging script + Vercel/Railway deployment plan.

## Strong "tell me about a hard problem" answers
- **Windows PowerShell launcher quirks:** scripts had to be ASCII-only (PS 5.1 reads BOM-less files
  as Windows-1252) and avoid merging native stderr into the error stream (it wraps as terminating
  errors under `Stop`). Diagnosed via the AST parser + empirical repro.
- **Build-time vs runtime config:** `NEXT_PUBLIC_*` bakes at build, so the Google Client ID flows as
  a Docker build arg / Vercel build env, not a runtime var.
- **App-wide silent CSS bug:** the brand accent used `*-cyan-DEFAULT`, but Tailwind v3 doesn't emit a
  `-DEFAULT` utility — a one-line alias restored the accent everywhere.

## Files worth opening live
`src/SentinelAI.Api/Program.cs` · `.../Auth/Auth.Application/Services/AuthService.cs` ·
`.../Detection/.../Detectors/*` · `.../Incidents/.../IncidentService.cs` ·
`frontend/src/hooks/useAlertHub.ts` · `docs/architecture.md`.
