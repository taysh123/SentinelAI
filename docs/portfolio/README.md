# SentinelAI — Portfolio Walkthrough

> **SentinelAI** is a production-grade, AI-powered Security Operations Center (SOC) platform —
> an event-driven detection pipeline, real-time analyst dashboard, optional AI alert analysis, and
> incident management. Modeled after CrowdStrike, Splunk, and Microsoft Sentinel.
>
> **Stack:** ASP.NET Core 10 modular monolith · PostgreSQL · Redis · RabbitMQ · SignalR ·
> Next.js 15 · TypeScript · Tailwind · Zustand. **8 bounded contexts**, RS256 JWT auth, Docker.

A narrative tour of the product. Images are the 1920×1080 `portfolio/` set.

---

## 1. Sign in — built for an instant demo

No public registration (it's a closed SOC product). Three ways in: email/password, a **one-click
demo analyst**, or **Continue with Google** (which doubles as signup).

![Login](screenshots/portfolio/01-login.png)

---

## 2. SOC Overview — real-time security posture

Live metrics, an incidents-by-status widget, and a streaming alert feed — all updated in real time
over SignalR with a Redis backplane.

![Dashboard](screenshots/portfolio/04-dashboard.png)

---

## 3. Live alerts from the detection engine

Endpoint agents submit HMAC-signed events → normalization → four detectors (brute force,
suspicious PowerShell, port scan, privilege escalation) → composite threat scoring + MITRE
ATT&CK mapping → deduplicated, persisted, streamed alerts.

![Live Alerts](screenshots/portfolio/05-live-alerts.png)

---

## 4. AI analysis — optional, free by default

Expanding an alert (with AI mode on) shows a five-section analysis: **Summary, Risk Assessment,
MITRE Mapping, Recommended Actions, Investigation Steps**. The default provider is a free,
deterministic mock — behind a clean `IAiAnalysisService` seam so a user-keyed Claude/OpenAI
provider can drop in without any frontend change. No platform-owned keys; no cost by default.

![AI Analysis](screenshots/portfolio/06-ai-analysis.png)

The toggle is server-enforced via platform settings:

![Settings / AI Mode](screenshots/portfolio/07-settings-ai-mode.png)

---

## 5. Incidents — group alerts and work the case

Analysts group related alerts into incidents and move them through **Open → Investigating →
Resolved** on a Kanban board.

![Incident Kanban](screenshots/portfolio/08-incident-kanban.png)

The detail view adds assignment, linked alerts, analyst notes, and a full activity timeline (every
status change, assignment, and note is an append-only timeline entry + audit record).

![Incident Detail](screenshots/portfolio/09-incident-detail.png)

---

## 6. Architecture

![Architecture](screenshots/portfolio/11-architecture-overview.png)

**Highlights:** modular monolith with strict bounded-context isolation · event-driven pipeline on
RabbitMQ (MassTransit) · Redis for detection window state *and* the SignalR backplane · partitioned
PostgreSQL · RS256 JWT with refresh-token rotation, RBAC, rate limiting, and agent HMAC auth ·
one-command Docker startup · Vercel-ready frontend.

---

*All screenshots use synthetic data. See [`SCREENSHOTS.md`](SCREENSHOTS.md) for the full index and
the three resolution sets (GitHub / portfolio / case study).*
