# SentinelAI v0.8.1 — Release Notes

**Theme:** UI polish, the public screenshot/portfolio package, and the deployment plan.

This is a documentation- and polish-focused release on top of v0.8.0 (Incidents). No backend
behavior changed; the app remains free by default with AI as an optional mode.

## Fixes (frontend)

- **Restored the brand cyan accent across the entire app.** The Tailwind config defined
  `cyan.DEFAULT`, but Tailwind v3 does not emit a `-DEFAULT` utility — and the whole UI used
  `*-cyan-DEFAULT` classes, so the accent was silently missing everywhere (login buttons, AI panel,
  nav, badges). A one-line config alias fixes it app-wide.
- **"Continue with Google" now renders in English** regardless of geo-IP (forced GIS locale).
- **The alert feed seeds on load.** The dashboard and alerts pages were blank until a *new* alert
  streamed in; they now fetch recent alerts on connect, then live-update over SignalR — the right
  behavior for a SOC console.

## Added

- **Screenshot & portfolio package** — `docs/portfolio/` with 11 screens in three sets
  (GitHub / portfolio / case-study), an index (`SCREENSHOTS.md`), a narrative walkthrough, and a
  reusable Playwright capture script (`scripts/screenshots/`) + demo seeder (`scripts/seed-demo.ps1`).
- **Architecture diagram** — rendered overview image + a Mermaid diagram in `docs/architecture.md`.
- **README "Screenshots" section** embedding the key screens.
- **Deployment plan** — `docs/DEPLOYMENT.md` (Vercel frontend + backend hosting).

## Verification

- Frontend `tsc --noEmit` + `npm run build`: clean. Backend build + 103 unit tests: green.
- All 11 screenshots captured from the live app with realistic demo data and visually verified.

## Run

```powershell
./scripts/start.ps1     # or scripts\start.bat
```

No database migration is required from v0.8.0.
