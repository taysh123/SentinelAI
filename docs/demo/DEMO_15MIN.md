# SentinelAI — 15-Minute Demo Script

A deeper, narrated walkthrough that shows the *pipeline*, the *realtime*, the *AI*, the *incident
workflow*, and the *engineering* behind it. Pairs well with `docs/architecture.md`.

**Setup:** `./scripts/start.ps1`; second terminal ready for `./scripts/Invoke-AttackSimulation.ps1`.

## 0. Framing (1 min)
"SentinelAI ingests security events from endpoint agents, detects threats, scores them against
MITRE ATT&CK, and streams alerts to analysts in real time — with optional AI explanations and full
incident management. It's a modular monolith (8 bounded contexts) designed to split into services
later without a rewrite."

## 1. Auth & access model (2 min)
- **Click:** open `http://localhost:3000` → redirected to **/login**.
- **Say:** "It's a closed product — no public registration. Three ways in: email/password for
  provisioned users, a one-click **demo analyst**, and **Continue with Google** (which doubles as
  signup). All issue the same RS256 JWTs with refresh-token rotation."
- **Click:** **Sign in as demo analyst** → **/dashboard**.
- **Show:** hard-refresh (F5) — you stay logged in (hydrated auth). *Expected:* no redirect to login.

## 2. The realtime pipeline, live (3 min)
- **Click:** sidebar → **Alerts**; keep it open.
- **Run** in the terminal: `./scripts/Invoke-AttackSimulation.ps1` (4 attack scenarios).
- **Say:** "Each agent submission is HMAC-signed, queued through RabbitMQ, normalized, evaluated by
  four detectors over Redis window state, scored, and streamed back via SignalR."
- **Show:** new alerts appear in the feed without refresh. *Expected:* brute-force, PowerShell,
  port-scan, privilege-escalation alerts with severity + MITRE tags.

## 3. AI analysis — optional & free (3 min)
- **Click:** sidebar → **Settings** → toggle **AI-Powered Analysis** ON (note the "Paid feature"
  framing and "runs fully without AI calls or cost" copy).
- **Click:** **Alerts** → expand an alert.
- **Show:** the **5-section panel** — Summary, Risk Assessment, MITRE Mapping, Recommended Actions,
  Investigation Steps. *Expected:* "Mock provider" label (free, deterministic).
- **Say:** "It's behind an `IAiAnalysisService` seam selected by config — a user-keyed Claude/OpenAI
  provider drops in with no frontend change. No platform-owned keys; AI never runs unless enabled."

## 4. Incident management (3 min)
- **Click:** in the expanded alert → **Create incident** → land on the incident.
- **Show:** **status workflow** (Open → Investigating → Resolved sets a resolved timestamp),
  **Assign to me**, **linked alerts** (with unlink), a **notes** composer, and the **activity
  timeline** (every action is an append-only entry + audit record).
- **Click:** sidebar → **Incidents** → the **Kanban board** (Open / Investigating / Resolved).
- **Say:** "Incident severity and MITRE are derived from the linked alerts. Updates broadcast on a
  dedicated SignalR hub."

## 5. Engineering & ops (2 min)
- **Show** `docs/architecture.md` diagram + the repo: 8 bounded contexts, RabbitMQ (MassTransit),
  Redis as detection state *and* SignalR backplane, partitioned PostgreSQL, 103 unit tests.
- **Show** `scripts/start.ps1` — one command brings up the whole Docker stack, auto-generates
  `.env` + JWT keys, waits for health, opens the browser.
- **Say:** "Deployment is planned for Vercel (frontend) + Railway (backend) — see
  `docs/DEPLOYMENT.md` and `docs/deployment/RAILWAY.md`."

## 6. Q&A buffer (1 min)
Likely questions and crisp answers:
- *"Why a modular monolith?"* One deployable, strict context isolation, event-driven — extractable later.
- *"How does realtime scale?"* SignalR + Redis backplane → multiple API instances share connections.
- *"Is the AI a gimmick?"* It's optional and free by default; the value is the clean provider seam and
  the structured 5-section output, not a specific vendor.

**Verified (API-level):** login/refresh, AI ON=5/5 & OFF=null, 18 alerts from the pipeline,
incident create→status→assign→note with a growing timeline, dashboard summaries, hub negotiate 200.
