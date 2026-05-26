# SentinelAI — Development Workflow

## Philosophy

SentinelAI follows an **architecture-first, incremental-implementation** workflow. Each feature or module goes through a defined lifecycle before any code is written. This prevents drift, avoids architectural debt, and ensures each bounded context remains independently understandable.

---

## Development Lifecycle (per feature or module)

Every non-trivial change follows these steps:

```
1. Brainstorm       → invoke brainstorming skill (superpowers)
2. Plan             → invoke writing-plans skill; write to docs/proposals/
3. Define contracts → API shapes, event payloads, DTO definitions
4. Define schema    → new tables or migrations needed
5. Security review  → identify threats, auth requirements
6. Implement        → module-by-module, bounded context first
7. Test             → unit + integration tests before marking done
8. Verify           → invoke verification-before-completion skill
9. Review           → invoke code-review skill before merge
10. Document        → update relevant docs/ files if behavior changed
```

---

## Skill Invocation Triggers

| Trigger Condition | Required Skill |
|------------------|---------------|
| Before any new module or bounded context | `writing-plans` (superpowers) |
| Before detection engine changes or new detectors | `brainstorming` (superpowers) |
| Before any UI component, page, or layout | `ui-ux-pro-max` |
| Frontend + backend can be developed in parallel | `subagent-driven-development` (superpowers) |
| SignalR disconnects, queue not processing, runtime error | `systematic-debugging` (superpowers) |
| Before marking any phase complete | `verification-before-completion` (superpowers) |
| Detection rules, scoring algorithms, auth flows | `test-driven-development` (superpowers) |
| Before auth, ingestion, or agent communication ships | `security-review` |
| AI analysis integration (Claude API) | `claude-api` |

---

## Branch Strategy

See `docs/git-workflow.md` for the full branch naming and merge policy.

Summary:
- `main` — production-ready, protected. No direct pushes.
- `develop` — integration branch. All feature PRs target `develop`.
- `feature/{context}/{description}` — bounded-context-scoped features
- `fix/{context}/{description}` — bug fixes
- `docs/{description}` — documentation-only changes

---

## Module Implementation Order (per phase)

When implementing a new module, always in this order:
1. **Domain layer** — entities, value objects, domain events, interfaces
2. **Application layer** — commands, queries, services, consumers (no infrastructure imports)
3. **Infrastructure layer** — repositories, external clients, RabbitMQ publishers
4. **API layer** — controllers, SignalR hub methods, DTOs
5. **Tests** — unit tests for domain/application, integration tests for infrastructure
6. **Frontend** — only after backend contracts are stable

---

## Context Window Discipline

When working on a bounded context, Claude Code reads only:
- Files within `src/SentinelAI.Modules/{Context}/`
- Files in `src/SentinelAI.SharedKernel/`
- The relevant `docs/` file for that context
- The specific migration or schema file for new tables

**Never scan the entire repository.** If you need to understand how another context works, read its `docs/bounded-contexts.md` entry, not its source code.

---

## PR Requirements

Every PR must include:
1. Description of what changed and why
2. Reference to the relevant bounded context
3. List of files changed (no unrelated files)
4. Test evidence (test run output or description of manual test)
5. Security considerations (if touching auth, ingestion, or external boundaries)
6. `dotnet build` passes with zero warnings
7. `dotnet test` passes with all tests green

---

## Incremental Implementation Rule

No PR should touch more than one bounded context's domain or application layer at a time. Infrastructure changes (migrations, Docker Compose updates) are exceptions.

**Forbidden in a single PR**:
- Changes to both Detection and Alerts domain logic
- A new feature + unrelated refactors
- Schema changes without a migration file

---

## Environment Setup

Local development requires Docker Desktop with Compose v2:

```bash
# Start all infrastructure services
docker compose up -d postgres redis rabbitmq

# Run the API
dotnet run --project src/SentinelAI.Api

# Run the frontend
cd frontend && npm run dev
```

See `docs/deployment-strategy.md` for full Docker Compose configuration.

---

## Definition of Done

A feature is complete when:
- [ ] All planned API endpoints respond correctly (manual or automated test)
- [ ] All RabbitMQ consumers process their expected messages
- [ ] Unit tests pass for domain/application logic
- [ ] Integration tests pass for infrastructure layer
- [ ] No `dotnet build` warnings
- [ ] No TypeScript errors (`npm run typecheck`)
- [ ] Security considerations reviewed
- [ ] Relevant `docs/` file updated if behavior changed
- [ ] `verification-before-completion` skill invoked and passed
- [ ] PR created and reviewed
