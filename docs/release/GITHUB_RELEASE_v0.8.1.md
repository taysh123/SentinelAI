# GitHub Release — v0.8.1

Copy/paste material to publish the GitHub Release. The `v0.8.1` tag is already pushed.

> **Note:** the `gh` CLI is not installed in the build environment, so this Release must be created
> by you — either via the GitHub web UI (steps below) or by installing/authenticating `gh`.

---

## Release title

```
SentinelAI v0.8.1 — AI-powered SOC platform (UI polish + portfolio package)
```

## Release description (paste into the body)

```markdown
**SentinelAI** is a production-grade, AI-powered Security Operations Center (SOC) platform —
an event-driven detection pipeline, a real-time analyst dashboard, optional AI alert analysis, and
incident management. Modeled after CrowdStrike, Splunk, and Microsoft Sentinel.

> Free to run by default. AI analysis is an **optional** mode (built-in mock provider — no API key,
> no external calls, no cost). A future real provider would require a **user-supplied** key.

### Highlights through v0.8.1
- 🛰️ **Event-driven pipeline** — agent (HMAC) → ingestion → 4 detectors → composite threat scoring
  + MITRE ATT&CK → deduplicated alerts.
- ⚡ **Realtime** — SignalR + Redis backplane; live alert feed and incident board.
- 🤖 **AI alert analysis (optional, free)** — 5-section panel (Summary, Risk, MITRE, Actions,
  Investigation) behind a clean provider seam.
- 🗂️ **Incidents** — group alerts → Open / Investigating / Resolved, with assignment, notes, and a
  full activity timeline.
- 🔐 **Auth** — RS256 JWT with refresh-token rotation, RBAC, rate limiting; demo, email/password,
  and **Continue with Google** (no public signup).
- 🐳 **One-step run** — `scripts/start.bat` brings up the whole stack with Docker.

### What's new in v0.8.1
- Restored the brand cyan accent across the entire UI (Tailwind v3 `-DEFAULT` fix).
- "Continue with Google" forced to English; alert feed now seeds on load (no more blank dashboard).
- Full screenshot / portfolio package (`docs/portfolio/`), architecture diagram, and a deployment
  plan (`docs/DEPLOYMENT.md`).

### Run it
```powershell
# Requires Docker Desktop
./scripts/start.ps1     # or double-click scripts\start.bat
# then click "Sign in as demo analyst"
```

📸 Screenshots & walkthrough: `docs/portfolio/`  ·  🏗️ Architecture: `docs/architecture.md`
🚀 Deploy: `docs/DEPLOYMENT.md`  ·  📝 Full notes: `docs/RELEASE_NOTES_v0.8.1.md`

**Tech:** ASP.NET Core 10 · PostgreSQL · Redis · RabbitMQ · SignalR · Next.js 15 · TypeScript ·
Docker · 8 bounded contexts.
```

---

## Asset

Attach the distributable zip (built locally; not committed — it's git-ignored):

```powershell
./scripts/build-release.ps1 -Version v0.8.1   # -> dist/SentinelAI-v0.8.1.zip  (~7.9 MB, 338 files)
```

The zip excludes `node_modules`, `bin`, `obj`, `.next`, `.git`, `.ai`, `dist`, and all `.env*`
files except `.env.example`; it includes `src/`, `frontend/`, `infra/`, `scripts/`, `docs/`,
`docker-compose.yml`, and the README.

---

## Publish — Option A: GitHub web UI

1. Go to **Releases → Draft a new release** (`https://github.com/taysh123/SentinelAI/releases/new`).
2. **Choose a tag:** `v0.8.1` (already exists).
3. **Release title:** paste the title above.
4. **Describe this release:** paste the description above.
5. **Attach binaries:** drag `dist/SentinelAI-v0.8.1.zip`.
6. Leave "Set as the latest release" checked → **Publish release**.

## Publish — Option B: `gh` CLI

```powershell
# one-time: install + auth
winget install --id GitHub.cli
gh auth login

# from the repo root
gh release create v0.8.1 `
  "dist/SentinelAI-v0.8.1.zip" `
  --title "SentinelAI v0.8.1 — AI-powered SOC platform (UI polish + portfolio package)" `
  --notes-file "docs/RELEASE_NOTES_v0.8.1.md" `
  --latest
```

---

## Pre-publish checklist

- [x] `v0.8.1` tag created and pushed (`git ls-remote --tags origin`).
- [x] `docs/RELEASE_NOTES_v0.8.1.md` present.
- [x] README "Screenshots" section + image paths resolve.
- [x] `docs/architecture.md` diagram + `docs/portfolio/` package present.
- [x] `dist/SentinelAI-v0.8.1.zip` built; verified exclusions/inclusions (no `.env.local`).
- [ ] **(user)** Create the Release via Option A or B and attach the zip.
- [ ] **(user, optional)** Pin the repo / set the repo "About" + topics (see `docs/portfolio/RESUME.md`).
