# SentinelAI — Resume & Profile Package

Copy/paste-ready material. Pick the bullets that match the role; keep numbers and tech keywords.

---

## 1. Resume bullet points

**Concise (3 bullets):**
- Built **SentinelAI**, a production-grade AI-powered SOC platform (ASP.NET Core 10 modular monolith
  + Next.js 15) with an event-driven detection pipeline over **RabbitMQ**, **PostgreSQL**, and
  **Redis**, streaming alerts to a real-time dashboard via **SignalR**.
- Implemented secure auth — **RS256 JWT** with rotating one-time refresh tokens, **Google OAuth**
  (OIDC ID-token flow), RBAC, and HMAC-authenticated agent ingestion — plus an optional, pluggable
  **AI** alert-analysis layer behind a clean provider interface.
- Delivered full incident management (Kanban workflow, assignment, notes, audit timeline),
  **103 unit tests**, one-command **Docker** startup, and a **Vercel + Railway** deployment plan.

**Detailed (6 bullets):**
- Architected a **modular monolith with 8 bounded contexts** (Auth, Agents, Ingestion, Detection,
  Alerts, Incidents, ThreatScoring, AiAnalysis) communicating via RabbitMQ integration events with
  zero cross-context domain coupling — designed for future microservice extraction.
- Engineered the real-time pipeline: HMAC-signed agent events → normalization → 4 detectors over
  **Redis** window state → composite threat scoring with **MITRE ATT&CK** mapping → deduplicated
  alerts streamed via **SignalR with a Redis backplane** for horizontal scale.
- Built RS256 JWT authentication with **one-time, rotated, hashed refresh tokens** (token-family
  reuse detection) and added **Sign in with Google** that verifies the Google ID token server-side
  (`Google.Apis.Auth`) and auto-provisions users — signup + login in one flow, no client secret.
- Designed an **optional AI analysis** feature (5-section structured output) behind an
  `IAiAnalysisService` seam: a free deterministic provider ships by default; a user-keyed
  Claude/OpenAI provider drops in with no frontend change and no platform-owned keys.
- Implemented incident management on **EF Core / PostgreSQL** with a status workflow, assignment,
  notes, and an append-only audit timeline; broadcast updates over a dedicated SignalR hub.
- Productionized with **Docker Compose**, a one-command launcher (auto-generates secrets + JWT
  keys), 103 **xUnit** tests, a secret-safe release package, screenshots, and deployment docs for
  **Vercel** (frontend) + **Railway** (backend).

---

## 2. LinkedIn project description

> **SentinelAI — AI-Powered Security Operations Center (SOC) Platform**
>
> A full-stack, production-grade security monitoring platform I built end-to-end, modeled after
> CrowdStrike / Splunk / Microsoft Sentinel. Endpoint agents submit signed security events through a
> RabbitMQ pipeline; a detection engine evaluates them against MITRE ATT&CK and streams alerts to a
> real-time Next.js dashboard over SignalR. Analysts get optional AI-generated alert analysis and
> manage incidents through a Kanban workflow with a full audit timeline.
>
> **Tech:** ASP.NET Core 10 · C# · PostgreSQL · Redis · RabbitMQ · SignalR · Next.js 15 · TypeScript
> · RS256 JWT · Google OAuth · Docker. Modular monolith (8 bounded contexts), 103 unit tests,
> one-command startup, and a Vercel + Railway deployment plan.
>
> 🔗 Repo + screenshots: github.com/taysh123/SentinelAI

---

## 3. GitHub repo description (the "About" field + topics)

**About (short):**
> AI-powered Security Operations Center (SOC) platform — event-driven detection pipeline, real-time
> SignalR dashboard, optional AI alert analysis, and incident management. ASP.NET Core + Next.js.

**Suggested topics:**
`dotnet` `aspnetcore` `csharp` `nextjs` `typescript` `signalr` `postgresql` `redis` `rabbitmq`
`jwt` `oauth` `security` `soc` `siem` `mitre-attack` `docker` `modular-monolith` `realtime`

---

## 4. Portfolio website description

> **SentinelAI** is a production-grade, AI-powered Security Operations Center platform I designed and
> built end-to-end. It collects security events from endpoint agents, detects threats through a
> queue-based pipeline, scores them against MITRE ATT&CK, and streams alerts to analysts in real time
> — with optional AI explanations and full incident management. Built as a modular monolith on
> ASP.NET Core with a Next.js dashboard, backed by PostgreSQL, Redis, and RabbitMQ, secured with
> RS256 JWT and Google OAuth, tested, Dockerized, and ready to deploy to Vercel + Railway.

---

## 5. Interview talking points

- **System design:** why a modular monolith with bounded contexts (one deployable, strict isolation,
  microservice-extractable) and how RabbitMQ decouples pipeline stages.
- **Realtime:** SignalR + Redis backplane for multi-instance fan-out; authenticating WebSockets via
  query token; seeding the feed from REST so the console isn't blank on load.
- **Auth & security:** RS256 vs HS256, refresh-token rotation + reuse detection, verifying Google ID
  tokens server-side, rate-limiting before JWT validation, agent HMAC.
- **Extensibility:** the `IAiAnalysisService` provider seam — adding a real LLM provider without
  touching the frontend or callers, keys user-supplied.
- **Data:** partitioned event tables, EF Core mapping to existing schemas, deriving incident severity
  from linked alerts, append-only audit timeline.
- **Delivery:** one-command Docker startup, secret-safe release packaging, deployment to Vercel +
  Railway, and 103 tests covering detectors, scoring, auth, and incidents.

---

## 6. STAR-format stories

**S/T/A/R — Real-time pipeline that doesn't block ingestion**
- **Situation:** Agents can burst thousands of events; synchronous processing would stall the API.
- **Task:** Ingest fast, process reliably, deliver alerts in real time.
- **Action:** Made ingestion enqueue to RabbitMQ and return immediately; built staged consumers
  (normalize → detect → score → alert) with per-stage retries; streamed results via SignalR with a
  Redis backplane.
- **Result:** Non-blocking ingestion with an end-to-end live path; the dashboard reflects an attack
  within seconds, and the design scales horizontally.

**S/T/A/R — Extensible AI without vendor lock-in or cost-by-default**
- **Situation:** Wanted AI alert analysis but without forcing a paid key or coupling to one vendor.
- **Task:** Ship useful AI that's free by default and swappable.
- **Action:** Defined `IAiAnalysisService` with a config-selected provider; shipped a deterministic
  5-section mock; kept a real user-keyed provider a drop-in with no frontend change; enforced the
  toggle server-side.
- **Result:** AI is free and on-by-choice; adding a real provider is a one-class change — clean
  extensibility the interviewer can see in the code.

**S/T/A/R — A green build hiding an app-wide UI bug**
- **Situation:** While preparing screenshots, the brand accent looked missing across the app despite
  passing builds.
- **Task:** Find why and fix it without churn.
- **Action:** Traced it to Tailwind v3 not emitting a `-DEFAULT` utility while the codebase used
  `*-cyan-DEFAULT`; added a one-line color alias to restore the accent everywhere; verified by
  re-rendering, not just rebuilding.
- **Result:** One config line restored the brand accent app-wide — a reminder that builds passing ≠
  UI correct, and that verification means *looking* at output.

**S/T/A/R — Reliable, secret-safe "download and run" distribution**
- **Situation:** Wanted the project to feel like a product anyone can run, on Windows, in one step.
- **Task:** A launcher that's robust and never leaks secrets.
- **Action:** Wrote a PowerShell launcher that auto-creates `.env`, generates RS256 keys, brings up
  Docker, waits for health, and opens the browser; debugged PS 5.1 quirks (ASCII-only files; not
  merging native stderr into the error stream); built a release zip that excludes `node_modules`,
  build output, and all `.env*` except the example.
- **Result:** One double-click to run; a clean, secret-free release artifact — productionization as a
  deliberate phase, not an afterthought.
