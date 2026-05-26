# SentinelAI — Token Efficiency Rules for Claude Code

## Why This Document Exists

SentinelAI is a large, multi-context codebase. Uncontrolled context window usage leads to:
- Slower responses
- Stale context causing incorrect edits
- Cross-context coupling from over-reading

These rules exist to keep Claude Code fast, focused, and accurate.

---

## Rule 1: Read Only the Relevant Bounded Context

When working on a task:
- Identify which bounded context owns the change
- Read only files within `src/SentinelAI.Modules/{Context}/`
- Read `src/SentinelAI.SharedKernel/` if the task touches interfaces
- Read `docs/{relevant-doc}.md` for the context
- Do NOT scan other bounded contexts

**Exception**: API contract changes may require reading both the backend controller and the frontend API client types.

---

## Rule 2: No Full Repository Scans

Never use broad glob patterns like `**/*.cs` or `**/*.ts` against the full repository.

**Use instead**:
- `src/SentinelAI.Modules/Detection/**/*.cs` for detection context
- `frontend/src/components/alerts/**/*.tsx` for alert UI components
- `docs/detection-engine-design.md` for detection design context

---

## Rule 3: Use Docs Before Code

Before reading source code to understand behavior, read the relevant `docs/` file first. The documentation is the authoritative design reference and is far smaller than the source.

**Reading order**:
1. `docs/{context}.md` — understand the intent
2. `docs/proposals/{api|schema}.md` — understand the contract
3. Source files — only if docs are insufficient

---

## Rule 4: Target Modifications, Not Rewrites

When editing, identify the exact lines that need changing and use the Edit tool with a narrow `old_string`. Do not rewrite entire files when patching a single method.

**Forbidden**: Re-writing a 200-line service because you need to add one method.

**Correct**: Read the file, identify the insertion point, use Edit to add only the new method.

---

## Rule 5: Infrastructure Files Are Stable — Don't Re-read Them

Files like `docker-compose.yml`, `appsettings.json`, and migration SQL files change rarely. Once read in a session, do not re-read them unless the task specifically involves modifying them.

---

## Rule 6: Schemas Over ORM Models

When you need to understand the data model, read `docs/proposals/database-schema.md` first. Only read EF Core entity files if you need to understand relationship configuration specifics.

---

## Rule 7: One Migration Per Change

When adding database tables or columns, create one focused migration file. Do not batch unrelated schema changes into a single migration.

---

## Rule 8: Frontend Components Are Isolated

Frontend component files are small and self-contained. When working on a UI component:
- Read only the specific component file and its direct imports
- Do not read the entire `components/` tree
- Types are in `frontend/src/types/` — read the relevant type file only

---

## Rule 9: Use the Plan as Context

At the start of each implementation session, the plan file (`sprightly-munching-crab.md`) contains the full architecture context. Use it before reading source files to orient on what needs to be built.

---

## Rule 10: Stop Reading When You Have Enough

If a task requires adding a new RabbitMQ consumer:
- Read the existing consumer that is most similar (one file)
- Do not read all consumers to understand "patterns"
- One example is sufficient

Apply the principle: read the minimum number of files to do the task correctly.
