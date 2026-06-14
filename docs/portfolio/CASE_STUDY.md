# SentinelAI — Case Study (Full)

> A production-grade, AI-powered **Security Operations Center (SOC)** platform — built end-to-end:
> event-driven detection pipeline, real-time analyst dashboard, optional AI alert analysis, and
> incident management. Modeled after CrowdStrike, Splunk, and Microsoft Sentinel.

![Dashboard](screenshots/portfolio/04-dashboard.png)

---

## 1. Project summary

SentinelAI ingests security events from endpoint agents, detects threats in near-real-time, scores
them against the MITRE ATT&CK framework, and streams alerts to analysts — who then triage them into
incidents and (optionally) get AI-generated explanations. It is a **modular monolith** (8 bounded
contexts) on ASP.NET Core 10 with a Next.js 15 dashboard, backed by PostgreSQL, Redis, and RabbitMQ,
and shipped with one-command Docker startup, 103 automated tests, and a documented cloud deployment
path (Vercel + Railway).

**Status:** feature-complete through v0.8.1; free to run, AI optional.

## 2. Problem statement

Security teams drown in raw events. They need a system that (a) **collects** signals from many
endpoints, (b) **detects** real threats without manual log-grepping, (c) surfaces them **in real
time** with enough context (severity, MITRE technique) to act, and (d) lets analysts **work
incidents** as cases. Commercial SOC tools (CrowdStrike/Splunk/Sentinel) do this at enterprise
scale and cost. The goal here was to build a faithful, working slice of that experience — with
correct architecture and security — as a portfolio-grade system, not a CRUD demo.

## 3. Architecture overview

![Architecture](screenshots/portfolio/11-architecture-overview.png)

A **modular monolith** with eight bounded contexts (Auth, Agents, Ingestion, Detection, Alerts,
Incidents, ThreatScoring, AiAnalysis). Each is a Domain / Application / Infrastructure trio with
**no cross-context domain imports** — contexts communicate via **RabbitMQ integration events** or
DTOs. This keeps a single deployable unit while preserving the seams to extract microservices later.

**Event flow:** Agent (HMAC-signed NDJSON) → Ingestion (validate/normalize) → RabbitMQ → Detection
(4 detectors over Redis window state) → ThreatScoring (composite + MITRE) → Alerts (persist, dedup)
→ SignalR → dashboard. Incidents and AI analysis sit alongside, driven by the REST API.

## 4. Technology stack

| Layer | Tech |
|---|---|
| Backend | ASP.NET Core 10 (modular monolith), EF Core, MassTransit |
| Data | PostgreSQL 16 (partitioned events), Redis 7, RabbitMQ 3.13 |
| Realtime | SignalR + Redis backplane |
| Frontend | Next.js 15 (App Router), TypeScript, Tailwind, Zustand, Recharts |
| Auth | RS256 JWT + refresh rotation, Google OIDC (GIS), RBAC |
| Tooling | Docker Compose, xUnit/NSubstitute/FluentAssertions, Playwright (screenshots) |

## 5. Security features

- **RS256 JWT** access tokens (15 min) with **one-time, rotated refresh tokens** stored as SHA-256
  hashes and a token **family id** for reuse detection.
- **Google sign-in** via the GIS ID-token flow: the backend verifies the ID token (audience = your
  Client ID) with the official `Google.Apis.Auth`, then issues the app's own JWTs. No client secret
  in the browser; **no platform-owned keys**.
- **RBAC** (Viewer / Analyst / Admin) policies; **rate limiting runs before** JWT validation;
  **agent HMAC-SHA256** authentication for event submission; secrets via env only.

![Login](screenshots/portfolio/01-login.png)

## 6. AI features

![AI Analysis](screenshots/portfolio/06-ai-analysis.png)

AI analysis is **optional and free by default**. Expanding an alert (AI on) yields a structured
**5-section** result: Summary, Risk Assessment, MITRE Mapping, Recommended Actions, Investigation
Steps. It sits behind an `IAiAnalysisService` seam selected by config — the shipped provider is a
**deterministic mock** (no key, no calls), and a **user-keyed** Claude/OpenAI provider implements
the same interface with **zero frontend change**. AI is server-enforced via platform settings.

## 7. Realtime features

SignalR with a **Redis backplane** streams alerts and incident updates to the dashboard. Clients
authenticate the WebSocket via an access-token query param (re-attached server-side because hubs
can't read the `Authorization` header). The feed **seeds from REST on connect** then live-updates,
so the console is never blank. The backplane means multiple API instances share connections.

## 8. Incident management features

![Incident Kanban](screenshots/portfolio/08-incident-kanban.png)

Analysts **group related alerts into incidents** and work them through **Open → Investigating →
Resolved** on a Kanban board. The detail view adds assignment, linked alerts (with unlink), analyst
notes, and a full **activity timeline** — where notes *and* every action (status change, assignment,
link) are append-only timeline rows, i.e. one audit trail. Incident severity and MITRE techniques are
derived from the linked alerts, and updates broadcast on a dedicated SignalR hub.

![Incident Detail](screenshots/portfolio/09-incident-detail.png)

## 9. Deployment architecture

Two independently deployable units:
- **Frontend → Vercel** (Next.js, root `frontend/`). Env: `NEXT_PUBLIC_API_URL`,
  `NEXT_PUBLIC_GOOGLE_CLIENT_ID`.
- **Backend → Railway** (API container from `infra/docker/api.Dockerfile`) + managed **PostgreSQL**
  and **Redis**, with **RabbitMQ** via CloudAMQP. Env maps the verified config keys
  (`ConnectionStrings__*`, `Jwt__*`, `Google__ClientId`, `Cors__AllowedOrigins`).

The browser opens `wss://<api>/hubs/*` directly to the backend. See `docs/DEPLOYMENT.md` and
`docs/deployment/RAILWAY.md` for the full go-live checklist.

## 10. Lessons learned

- **Boundaries pay off.** Strict bounded-context isolation made each feature (AI, Incidents) a local
  change with a clear seam — and kept the option to split into services later.
- **Realtime needs a seed.** A live feed that only shows *new* events is blank on load; seeding from
  REST on connect was the difference between "broken" and "polished."
- **Config has two lifetimes.** `NEXT_PUBLIC_*` bakes at build; treating it as runtime config is a
  classic trap (solved with a Docker build arg / Vercel build env).
- **Verify rendering, not just builds.** A green build hid an app-wide CSS accent bug (Tailwind v3
  doesn't emit a `-DEFAULT` utility) — only visible by actually looking at the UI.
- **Production polish is its own phase.** One-command startup, ASCII-safe PowerShell, a release zip
  that excludes secrets, and honest docs turned a "repo" into a "product."

---

*Variants: [`CASE_STUDY_SHORT.md`](CASE_STUDY_SHORT.md) · [`CASE_STUDY_RECRUITER.md`](CASE_STUDY_RECRUITER.md).
Screenshot index: [`SCREENSHOTS.md`](SCREENSHOTS.md). Resume material: [`RESUME.md`](RESUME.md).*
