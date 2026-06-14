# SentinelAI — Case Study (Short)

> AI-powered **Security Operations Center (SOC)** platform — built end-to-end. Event-driven
> detection pipeline → real-time dashboard → optional AI alert analysis → incident management.

![Dashboard](screenshots/portfolio/04-dashboard.png)

**What it does:** endpoint agents submit HMAC-signed events → a RabbitMQ pipeline normalizes,
detects (4 detectors over Redis state), scores against MITRE ATT&CK, and **streams alerts in real
time** (SignalR + Redis backplane). Analysts get an optional **5-section AI explanation** per alert
and **group alerts into incidents** (Open → Investigating → Resolved) with assignment, notes, and a
full timeline.

**Stack:** ASP.NET Core 10 (modular monolith, 8 bounded contexts) · PostgreSQL · Redis · RabbitMQ ·
SignalR · Next.js 15 / TypeScript · RS256 JWT + Google OAuth · Docker. 103 unit tests.

**Engineering highlights:**
- Modular monolith with strict context isolation (RabbitMQ integration events, no cross-context
  domain imports) — extractable into services later.
- RS256 JWT with rotated one-time refresh tokens; Google ID-token sign-in (no client secret, no
  platform keys); agent HMAC auth; RBAC; rate limiting before auth.
- Optional AI behind a clean `IAiAnalysisService` provider seam (free mock default; user-keyed real
  provider drops in with no frontend change).
- One-command Docker startup; Vercel + Railway deployment plan; secret-safe release packaging.

| AI analysis | Incidents |
|---|---|
| ![AI](screenshots/portfolio/06-ai-analysis.png) | ![Incidents](screenshots/portfolio/08-incident-kanban.png) |

**Links:** full case study → [`CASE_STUDY.md`](CASE_STUDY.md) · architecture → `../architecture.md`
· deploy → `../DEPLOYMENT.md`.
