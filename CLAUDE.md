# Aegis — Claude Code Guidance

## Project Identity

Aegis is a production-grade, AI-powered Security Operations Center (SOC) platform. It is modeled after CrowdStrike, Splunk, Microsoft Sentinel, and Datadog Security. It is NOT a CRUD application.

> Note: the codebase's internal namespaces, project files, and folder names still use the
> `SentinelAI` prefix (`SentinelAI.Api`, `SentinelAI.Modules`, etc.) — this is the project's
> former name, preserved intentionally as a technical identifier. See the rename report for
> why these were left unchanged.

## Tech Stack

| Layer | Technology |
|-------|-----------|
| Backend host | ASP.NET Core 8 (`SentinelAI.Api`) |
| Modules | Modular monolith under `SentinelAI.Modules/` |
| Realtime | SignalR + Redis backplane |
| Queue | RabbitMQ (topic + fanout exchanges) |
| Cache / State | Redis |
| Primary DB | PostgreSQL (partitioned tables) |
| Frontend | Next.js 14+ (App Router), TypeScript |
| UI library | shadcn/ui + TailwindCSS |
| Animation | Framer Motion |
| Charts | Recharts |
| State | Zustand |
| Container | Docker + Docker Compose |

## Repository Layout

```
SentinelAI/
├── CLAUDE.md
├── docs/                   ← Architecture docs (read before touching modules)
├── docs/proposals/         ← Schemas, API contracts, event lifecycle
├── src/
│   ├── SentinelAI.sln
│   ├── SentinelAI.Api/     ← Entry point, thin controllers, middleware, hubs
│   ├── SentinelAI.Modules/ ← 8 bounded contexts (see docs/bounded-contexts.md)
│   ├── SentinelAI.SharedKernel/ ← Interfaces only, no business logic
│   └── SentinelAI.Tests/
├── frontend/               ← Next.js app
└── infra/                  ← Docker, DB migrations, RabbitMQ topology
```

## Bounded Context Ownership

| Context | Owns | Key File Path |
|---------|------|--------------|
| Auth | User, RefreshToken | `src/SentinelAI.Modules/Auth/` |
| Agents | Agent, AgentPolicy | `src/SentinelAI.Modules/Agents/` |
| Ingestion | RawEvent, NormalizedEvent | `src/SentinelAI.Modules/Ingestion/` |
| Detection | DetectionRule, EvaluationContext | `src/SentinelAI.Modules/Detection/` |
| Alerts | Alert, AlertGroup | `src/SentinelAI.Modules/Alerts/` |
| Incidents | Incident, IncidentTimeline | `src/SentinelAI.Modules/Incidents/` |
| ThreatScoring | ThreatScore, MitreMapping | `src/SentinelAI.Modules/ThreatScoring/` |
| AiAnalysis | AnalysisRequest, AnalysisResult | `src/SentinelAI.Modules/AiAnalysis/` |

**Never import a domain entity from another bounded context.** Cross-context communication is via RabbitMQ integration events or DTOs only.

## Coding Conventions

### Backend (C#)
- Thin controllers: delegate to Application layer services immediately
- No business logic in Infrastructure layer — repositories are data-access only
- Each detector implements `IDetector` — the engine orchestrates, detectors are isolated
- All write operations (alerts, incidents, rules, agents) must write to `audit_log`
- Secrets via environment variables only — never in `appsettings.json`
- Structured logging everywhere: `ILogger<T>`, no `Console.WriteLine`

### Frontend (TypeScript)
- App Router only — no Pages Router patterns
- Components live in `frontend/src/components/{context}/`
- Shared hooks in `frontend/src/hooks/`
- API calls via typed client in `frontend/src/lib/api/` — no raw fetch in components
- SignalR connection managed in `frontend/src/lib/signalr/`
- Zustand stores in `frontend/src/lib/stores/`

### Naming
- Backend: PascalCase classes, camelCase locals, `I`-prefix interfaces
- Frontend: PascalCase components, camelCase hooks (`use` prefix), kebab-case filenames
- DB: snake_case columns and tables
- RabbitMQ routing keys: `{domain}.{entity}.{verb}` (e.g., `events.raw.received`)

## Security Rules (non-negotiable)

1. Rate limiting middleware runs **before** JWT validation middleware
2. Access tokens: 15-minute expiry, RS256
3. Refresh tokens: one-time use, rotated on every refresh, stored as hash
4. Agent event submissions validated with `X-Agent-HMAC` header (HMAC-SHA256)
5. All responses include secure headers (HSTS, CSP, X-Frame-Options)
6. No plaintext secrets in any file committed to git

## Skill Invocation Triggers

| Moment | Skill to invoke |
|--------|----------------|
| Before any UI component work | `ui-ux-pro-max` |
| Before detection engine changes | brainstorming (superpowers) |
| Before any new module implementation | writing-plans (superpowers) |
| Frontend + backend in parallel | subagent-driven-development (superpowers) |
| SignalR / queue pipeline bugs | systematic-debugging (superpowers) |
| Before marking any phase complete | verification-before-completion (superpowers) |
| Detection rules, scoring logic | test-driven-development (superpowers) |
| Before auth/ingestion/agent code ships | `security-review` |
| AI analysis integration | `claude-api` |

## Forbidden Patterns

- God services or god classes
- Cross-context domain entity imports
- Business logic in controllers or repositories
- Secrets in source files
- Bulk file rewrites when only targeted changes are needed
- Scanning the entire repository when only a bounded context is relevant
- Giant migration files — one concern per migration

## Module Isolation Rule

When working on a bounded context, only read files within that context and SharedKernel. Do not scan unrelated modules.

## Documentation

Read these before making architectural decisions:
- `docs/architecture.md` — system overview and technology choices
- `docs/bounded-contexts.md` — context ownership and contracts
- `docs/detection-engine-design.md` — detection rule tiers and DSL
- `docs/security-architecture.md` — JWT, RBAC, agent auth
- `docs/realtime-architecture.md` — SignalR hub and Redis backplane
- `docs/proposals/database-schema.md` — full PostgreSQL schema
- `docs/proposals/api-structure.md` — all REST endpoints and SignalR methods
- `docs/proposals/event-lifecycle.md` — end-to-end event flow
