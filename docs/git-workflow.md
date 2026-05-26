# SentinelAI — Git Workflow

## Branch Strategy

### Protected Branches

| Branch | Purpose | Push policy |
|--------|---------|-------------|
| `main` | Production-ready code | PR only, requires 1 approval, CI green |
| `develop` | Integration branch | PR only, CI green |

### Feature Branch Naming

```
feature/{context}/{short-description}
fix/{context}/{short-description}
docs/{short-description}
infra/{short-description}
test/{context}/{short-description}
```

**Context** maps to bounded context names: `auth`, `agents`, `ingestion`, `detection`, `alerts`, `incidents`, `scoring`, `ai-analysis`, `frontend`, `shared`.

**Examples**:
```
feature/detection/brute-force-detector
feature/alerts/signalr-hub
fix/auth/refresh-token-rotation
docs/detection-engine-design
infra/docker-compose-rabbitmq
test/detection/port-scan-unit-tests
```

---

## Commit Message Format

```
{type}({context}): {short description}

{optional body — why, not what}
```

**Types**: `feat`, `fix`, `test`, `docs`, `refactor`, `infra`, `chore`

**Examples**:
```
feat(detection): add BruteForceDetector with Redis sliding window

fix(auth): rotate refresh token family on reuse detection

test(ingestion): add integration test for HMAC validation failure

docs(architecture): update bounded context ownership table

infra(docker): add healthcheck for RabbitMQ service
```

---

## Merge Policy

- All PRs target `develop` (not `main`)
- `develop` → `main` only on planned release milestones
- Squash merge preferred for feature branches (clean history on `develop`)
- No force pushes to `main` or `develop`
- No `--no-verify` to bypass pre-commit hooks

---

## PR Checklist

Before creating a PR:
- [ ] Branch targets `develop`
- [ ] `dotnet build` — zero warnings
- [ ] `dotnet test` — all green (Unit + Architecture minimum)
- [ ] No unrelated files changed
- [ ] Security considerations noted if touching auth/ingestion/API boundaries
- [ ] Relevant `docs/` file updated if behavior changed
- [ ] PR description explains WHY (not just what changed)

---

## Git Hygiene

- Never commit `.env` files or secrets
- Never commit `obj/`, `bin/`, `node_modules/`, `.next/`
- Rebase feature branch on `develop` before PR (keep history clean)
- Delete feature branches after merge
- Tag releases on `main`: `v{major}.{minor}.{patch}`
