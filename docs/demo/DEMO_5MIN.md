# SentinelAI — 5-Minute Demo Script

**Goal:** show a working, AI-powered SOC end-to-end in five minutes.

**Before you start:** `./scripts/start.ps1` (or `scripts\start.bat`), then in a second terminal
`./scripts/seed-demo.ps1` to populate alerts + incidents. The browser opens to
`http://localhost:3000`.

| # | Say this | Click path | Expected on screen |
|---|---|---|---|
| 1 | "SentinelAI is an AI-powered SOC platform — like a mini CrowdStrike/Sentinel. No signup; one click to try." | On the login page, click **Sign in as demo analyst** | Lands on **SOC Overview**; top-right shows a green **● Live** indicator |
| 2 | "The dashboard is real-time. These metrics and the feed update over SignalR as events arrive." | Point at the metric cards + **Incidents by Status** widget + **Live Alert Feed** | Active/Critical/Live-Feed/Open-Incidents counts; a populated alert feed |
| 3 | "Alerts come from an event pipeline: agents send signed events → detection → MITRE scoring." | Sidebar → **Alerts** | List of alerts with severity badges (e.g. *Privilege escalation*, *Brute force*, *Port scan*) |
| 4 | "Turn on optional AI analysis — free by default, no API key." | Sidebar → **Settings** → toggle **AI-Powered Analysis** on → back to **Alerts** → click an alert row | Row expands into a **5-section AI panel**: Summary, Risk Assessment, MITRE Mapping, Recommended Actions, Investigation Steps |
| 5 | "Analysts group alerts into incidents and work them like a case." | In the expanded alert click **Create incident** → you land on the incident → set status **Investigating**, click **Assign to me**, add a note | Incident detail with status workflow, linked alert, assignee, and a growing **timeline** |
| 6 | "And it's one-command to run and deploy-ready." | Sidebar → **Incidents** | Kanban board: **Open / Investigating / Resolved** columns with cards |

**Close (15s):** "Built with ASP.NET Core, PostgreSQL, Redis, RabbitMQ, SignalR, and Next.js —
8 bounded contexts, JWT + Google auth, Dockerized, and documented for deployment to Vercel + Railway."

**Verified outputs (API-level):** demo login → admin token; AI ON → 5/5 sections, OFF → none;
incident create syncs severity from the alert; SignalR `/hubs/alerts` negotiate → HTTP 200.
