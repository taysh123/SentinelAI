# SentinelAI v0.8.0 — Release Notes

**Theme:** Phase 5C — Incident management.

## Highlights

- **Incidents.** Analysts group related alerts into incidents and work them through a lifecycle
  (**Open → Investigating → Resolved**). Built on the existing `incidents` / `incident_timeline`
  tables — no schema migration required.
- **Kanban board** (`/incidents`) with three status columns, fed by an initial fetch and kept
  live over SignalR (`/hubs/incidents`).
- **Incident detail** page: status controls, assignment ("assign to me"), linked alerts (with
  unlink), a notes/comments composer, and a full **activity timeline**.
- **Manual grouping:** a "Create incident" action on any expanded alert spins up an incident from
  that alert. Incident severity and MITRE techniques are derived from the linked alerts.
- **Dashboard widgets:** the "Open Incidents" metric is now live, plus an "Incidents by Status"
  widget — both update in real time.
- **Realtime preserved:** the alert stream, attack simulation, and AI mode are untouched;
  incidents broadcast on a separate hub.

## API (new)

| Method | Route | Policy |
|---|---|---|
| GET | `/api/v1/incidents` (`?status=`) | Viewer |
| GET | `/api/v1/incidents/summary` | Viewer |
| GET | `/api/v1/incidents/{id}` | Viewer |
| POST | `/api/v1/incidents` | Analyst |
| PATCH | `/api/v1/incidents/{id}/status` | Analyst |
| PATCH | `/api/v1/incidents/{id}/assign` | Analyst |
| POST | `/api/v1/incidents/{id}/notes` | Analyst |
| POST / DELETE | `/api/v1/incidents/{id}/alerts` (link / unlink) | Analyst |

WebSocket: `/hubs/incidents` — emits `IncidentCreated` / `IncidentUpdated`.

## Implementation notes

- New `Incidents` module (Domain/Application/Infrastructure) mirroring the Auth (read+write EF)
  and Alerts (SignalR) patterns. `IncidentService` appends a timeline entry and writes the audit
  log on every mutation, then broadcasts. Notes/comments are timeline entries.
- Every mutation is `analyst`-gated; reads are `viewer`.

## Verification

- Backend build: 0 errors. Unit tests: **103 pass** (incl. 8 new `IncidentServiceTests`).
- Frontend `tsc` + `npm run build`: clean (new `/incidents` and `/incidents/[id]` routes).
- Runtime: full lifecycle exercised against Postgres — create (incl. from a live alert with
  severity/MITRE sync), status workflow (resolved sets `resolved_at`), assign (assignee email
  resolved), notes, and an ordered timeline. Alert pipeline + AI mode unaffected.

## Run

```powershell
./scripts/start.ps1     # or scripts\start.bat
```

Upgrading a pre-v0.8.0 local database needs no migration (the incidents tables already exist in
`init.sql`). Sign in → **Incidents** in the sidebar, or expand an alert and click "Create
incident".
