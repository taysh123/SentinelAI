# SentinelAI — Security Architecture

## Threat Model Summary

SentinelAI is a security-critical platform. A compromise of SentinelAI itself would allow an attacker to:
- Suppress or forge security alerts
- Enumerate the monitored infrastructure topology
- Intercept agent communications
- Access incident investigation data

All design decisions must account for this elevated risk profile.

---

## Authentication

### User Authentication (JWT + Refresh Token)

**Access Token**:
- Algorithm: RS256 (asymmetric — private key signs, public key verifies)
- Expiry: 15 minutes
- Claims: `sub` (user_id), `role`, `email`, `jti` (unique token ID), `iat`, `exp`
- Storage (client): memory only — never `localStorage`, never cookie without `HttpOnly` + `SameSite=Strict`

**Refresh Token**:
- Format: cryptographically random 256-bit value, URL-safe base64
- Storage (server): HMAC-SHA256 hash stored in `refresh_tokens` table
- Expiry: 7 days
- Rotation: one-time use. Every `/auth/refresh` call invalidates the presented token and issues a new one
- Storage (client): `HttpOnly`, `Secure`, `SameSite=Strict` cookie

**Replay Attack Mitigation**:
- Each access token's `jti` is added to a Redis blacklist on `/auth/logout` (TTL = token remaining lifetime)
- Every authenticated request checks `jti` against the Redis blacklist before processing

**Refresh Token Theft Mitigation**:
- Refresh token family tracking: if a revoked token is reused, the entire token family is revoked (all sessions for that user invalidated)
- `user_agent` and `ip_address` stored with each refresh token for anomaly detection

### Agent Authentication

Agents are not human users. They use a separate authentication flow:

**Enrollment Flow**:
1. Admin generates a one-time enrollment token (UUID, stored hashed in DB, TTL: 24h)
2. Agent calls `POST /api/v1/agents/register` with the enrollment token
3. On success: enrollment token invalidated, agent record created, agent JWT issued
4. Agent stores JWT securely on disk (key file, restricted permissions)

**Agent JWT**:
- Expiry: 30 days
- Claims: `sub` (agent_id), `role: "agent"`, `host_id`, `jti`
- Auto-renewed: on every heartbeat call, if token has <7 days remaining, a new token is returned in the response

**Event Submission HMAC**:
- Each `POST /api/v1/agents/{id}/events` request includes header: `X-Agent-HMAC: <value>`
- Value: `HMAC-SHA256(request_body_bytes, agent_secret)` encoded as hex
- `agent_secret`: 256-bit random value generated at enrollment, stored hashed in DB, transmitted to agent once at enrollment
- Server recomputes HMAC before processing any events; mismatches return 401

---

## Authorization (RBAC)

### Roles

| Role | Description |
|------|-------------|
| `admin` | Full platform access including user management and rule administration |
| `analyst` | Investigate and manage alerts and incidents; view agents and rules |
| `viewer` | Read-only access to alerts, incidents, agents, rules |
| `agent` | Machine identity; can submit events and read own policy only |

### Permission Matrix

| Resource | admin | analyst | viewer | agent |
|----------|-------|---------|--------|-------|
| Alerts — read | ✓ | ✓ | ✓ | — |
| Alerts — update status/assign | ✓ | ✓ | — | — |
| Incidents — read | ✓ | ✓ | ✓ | — |
| Incidents — create/update | ✓ | ✓ | — | — |
| Incidents — trigger AI analysis | ✓ | ✓ | — | — |
| Agents — read all | ✓ | ✓ | ✓ | — |
| Agents — update status | ✓ | — | — | — |
| Agents — self heartbeat/events | — | — | — | ✓ |
| Detection rules — read | ✓ | ✓ | ✓ | ✓ |
| Detection rules — create/update | ✓ | — | — | — |
| Users — manage | ✓ | — | — | — |
| Audit log — read | ✓ | — | — | — |

### RBAC Implementation

ASP.NET Core policy-based authorization:
```csharp
// PolicyNames.cs (SharedKernel)
public static class PolicyNames
{
    public const string AdminOnly = "AdminOnly";
    public const string AnalystOrAbove = "AnalystOrAbove";
    public const string ViewerOrAbove = "ViewerOrAbove";
    public const string AgentOnly = "AgentOnly";
}
```

Policies registered in `Auth.Infrastructure`, applied via `[Authorize(Policy = PolicyNames.AnalystOrAbove)]` on controllers.

---

## Secure Headers

All API responses include:

```
Strict-Transport-Security: max-age=31536000; includeSubDomains; preload
X-Content-Type-Options: nosniff
X-Frame-Options: DENY
Content-Security-Policy: default-src 'self'; script-src 'self'; object-src 'none'
Referrer-Policy: strict-origin-when-cross-origin
Permissions-Policy: geolocation=(), microphone=(), camera=()
X-Request-ID: {correlation-id}
```

Implemented in `SecurityHeadersMiddleware` — applied globally before routing.

---

## Rate Limiting

Implemented via ASP.NET Core's built-in rate limiter (`Microsoft.AspNetCore.RateLimiting`), applied **before** authentication middleware:

| Endpoint Group | Limit | Window | Strategy |
|---------------|-------|--------|----------|
| `POST /auth/login` | 10 req | 1 min | Fixed window, per IP |
| `POST /auth/refresh` | 20 req | 1 min | Fixed window, per IP |
| `POST /agents/{id}/events` | 100 req | 1 min | Sliding window, per agent ID |
| `POST /agents/{id}/heartbeat` | 10 req | 5 min | Fixed window, per agent ID |
| All dashboard API endpoints | 1000 req | 1 min | Token bucket, per user ID |

On rate limit exceeded: `429 Too Many Requests` with `Retry-After` header.

---

## Input Validation

- All API request bodies validated via FluentValidation before reaching Application layer
- NDJSON event batches: max 10K events per request, max 1MB per event, required field presence checks
- SQL injection: mitigated by EF Core parameterized queries — no raw SQL with user input
- XSS: API is JSON-only; frontend uses React's automatic escaping
- Path traversal: agent IDs and resource IDs validated as UUIDs at model binding layer

---

## Secrets Management

**Rule**: No secret values in any committed file. `.env.example` documents required variable names with placeholder values only.

| Secret | Storage |
|--------|---------|
| `POSTGRES_PASSWORD` | Environment variable |
| `REDIS_PASSWORD` | Environment variable |
| `RABBITMQ_PASSWORD` | Environment variable |
| `JWT_PRIVATE_KEY` | Environment variable (PEM, base64-encoded) |
| `JWT_PUBLIC_KEY` | Environment variable (PEM, base64-encoded) |
| `CLAUDE_API_KEY` | Environment variable |
| Agent secrets | DB (hashed), transmitted once over TLS at enrollment |

In production: environment variables injected via secrets manager (Azure Key Vault, AWS Secrets Manager, or Kubernetes Secrets). Never in `appsettings.json` or Docker Compose files committed to git.

---

## Transport Security

- All external communication: TLS 1.2+ minimum, TLS 1.3 preferred
- Agent-to-platform: TLS + HMAC signature on request body
- SignalR WebSocket connections: authenticated via JWT on upgrade handshake
- Internal service-to-service (Redis, RabbitMQ, PostgreSQL): TLS in production, plaintext acceptable in local Docker network only

---

## Audit Logging

Every mutation to security-relevant resources writes to `audit_log`:

**Audited operations**:
- User login / logout / failed login
- Token issuance and revocation
- Agent registration, heartbeat, decommission
- Alert status changes, assignments
- Incident creation, status changes, AI analysis requests
- Detection rule create / update / delete / status change
- User create / update / role change

**Audit log schema**:
```sql
audit_log (
  id, actor_id, actor_type, action,
  resource_type, resource_id, metadata,
  ip_address, occurred_at
)
```

The audit log is append-only. No UPDATE or DELETE is ever executed against `audit_log`. Application-level access control: only `admin` role can read audit log via API.

---

## SignalR Security

- WebSocket upgrade requires valid JWT in `Authorization` header or `access_token` query parameter (SignalR convention)
- Hub methods check `Context.User.Identity.IsAuthenticated` before any operation
- Group membership filtered by RBAC: analysts see all severities; viewers see only Critical/High
- Per-user message filtering: incident data is filtered by assigned analyst where applicable
- Connection rate limiting: max 5 simultaneous SignalR connections per user

---

## Anti-Abuse Protections

- **Account lockout**: 5 consecutive failed logins → account locked for 15 minutes, admin notified via audit log
- **Enrollment token single use**: one-time tokens for agent registration cannot be replayed
- **Event deduplication**: identical events (same fingerprint) within 5-minute window are deduplicated in Redis, preventing alert storms from misconfigured agents
- **Correlation ID tracing**: every request gets a `X-Request-ID` header; all log entries include it for forensic traceability

---

## Dependency Security

- `dotnet list package --vulnerable` run in CI on every PR
- `npm audit` run in CI on every PR
- Docker base images pinned to specific digest hashes in Dockerfiles
- No direct user-controlled input is ever passed to shell commands, OS APIs, or eval-equivalent functions
