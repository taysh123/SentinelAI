# SentinelAI — API Structure Proposal

## Conventions

- Base path: `/api/v1/`
- Authentication: `Authorization: Bearer {access_token}` on all endpoints except `/auth/login` and `/auth/refresh`
- Pagination: `?page=1&pageSize=50` (default page size: 50, max: 200)
- Filtering: query params specific to each resource
- Error format: `{ "error": { "code": "string", "message": "string", "details": {} } }`
- Success format: resource object or `{ "data": [...], "pagination": { "page", "pageSize", "total" } }`
- All IDs: UUID strings

---

## Authentication

### POST /api/v1/auth/login
**Auth**: None
**Body**:
```json
{ "email": "analyst@example.com", "password": "..." }
```
**Response 200**:
```json
{
  "accessToken": "eyJ...",
  "expiresIn": 900,
  "user": { "id": "uuid", "email": "...", "fullName": "...", "role": "analyst" }
}
```
Sets `HttpOnly; Secure; SameSite=Strict` cookie: `sentinelai_refresh`

**Response 401**: Invalid credentials
**Response 429**: Rate limited (10 req/min per IP)

---

### POST /api/v1/auth/refresh
**Auth**: Refresh token cookie
**Response 200**: New access token + new refresh token cookie (old one revoked)
**Response 401**: Token expired, revoked, or family compromised (all sessions invalidated)

---

### POST /api/v1/auth/logout
**Auth**: Bearer token
**Response 204**: Access token `jti` blacklisted, refresh token revoked

---

### GET /api/v1/auth/me
**Auth**: Bearer token
**Response 200**:
```json
{ "id": "uuid", "email": "...", "fullName": "...", "role": "analyst", "lastLogin": "..." }
```

---

## Agents

### POST /api/v1/agents/register
**Auth**: Enrollment token in `X-Enrollment-Token` header (not JWT)
**Body**:
```json
{
  "hostId": "WIN-ABC123",
  "hostname": "WORKSTATION-01",
  "osType": "Windows",
  "osVersion": "11 22H2",
  "agentVersion": "1.0.0"
}
```
**Response 201**:
```json
{
  "agentId": "uuid",
  "agentToken": "eyJ...",    // 30-day agent JWT
  "agentSecret": "hex...",   // HMAC secret — transmitted ONCE, store securely
  "policyVersion": 1,
  "configuration": { ... }
}
```

---

### POST /api/v1/agents/{id}/heartbeat
**Auth**: Agent JWT
**Headers**: `X-Agent-HMAC: hex...`
**Body**:
```json
{
  "agentVersion": "1.0.0",
  "policyVersion": 4,
  "eventBufferSize": 120,
  "cpuUsage": 3.2,
  "memoryUsageMb": 84
}
```
**Response 200**:
```json
{
  "status": "healthy",
  "newAgentToken": "eyJ...",  // Only present if token has <7 days remaining
  "policyChanged": false
}
```

---

### POST /api/v1/agents/{id}/events
**Auth**: Agent JWT
**Headers**: `X-Agent-HMAC: hex...`, `Content-Type: application/x-ndjson`
**Body**: NDJSON (one JSON object per line, max 10,000 events):
```
{"timestamp":"2026-05-27T10:00:00Z","eventType":"process_creation","data":{...}}
{"timestamp":"2026-05-27T10:00:01Z","eventType":"network_connection","data":{...}}
```
**Response 202**:
```json
{ "accepted": 1000, "rejected": 0, "batchId": "uuid" }
```
**Response 400**: Schema validation failure (returns first N error details)
**Response 413**: Batch exceeds 10,000 events

---

### GET /api/v1/agents/{id}/policy
**Auth**: Agent JWT
**Query**: `?version=4` (current policy version agent knows)
**Response 200**: Full policy object (if version changed)
**Response 304**: Policy unchanged

---

### GET /api/v1/agents
**Auth**: Analyst+ **RBAC**: `ViewerOrAbove`
**Query**: `?status=healthy&page=1&pageSize=50`
**Response 200**:
```json
{
  "data": [
    {
      "id": "uuid", "hostname": "...", "osType": "Windows", "status": "healthy",
      "agentVersion": "1.0.0", "lastHeartbeat": "...", "policyVersion": 4
    }
  ],
  "pagination": { "page": 1, "pageSize": 50, "total": 247 }
}
```

---

### GET /api/v1/agents/{id}
**Auth**: Bearer **RBAC**: `ViewerOrAbove`
**Response 200**: Full agent object with event volume stats

---

### PATCH /api/v1/agents/{id}/status
**Auth**: Bearer **RBAC**: `AdminOnly`
**Body**: `{ "status": "decommissioned" }`
**Response 200**: Updated agent object

---

## Alerts

### GET /api/v1/alerts
**Auth**: Bearer **RBAC**: `ViewerOrAbove`
**Query**: `?status=new&severityMin=70&ruleId=uuid&agentId=uuid&page=1&pageSize=50&sortBy=threatScore&sortDir=desc`
**Response 200**: Paginated alert list

---

### GET /api/v1/alerts/{id}
**Auth**: Bearer **RBAC**: `ViewerOrAbove`
**Response 200**:
```json
{
  "id": "uuid",
  "title": "RDP Brute Force from 192.168.1.5",
  "severity": 75,
  "threatScore": 0.82,
  "status": "new",
  "alertType": "temporal",
  "rule": { "id": "uuid", "name": "RDP Brute Force Detection" },
  "agent": { "id": "uuid", "hostname": "DC-01" },
  "mitreTechniques": ["T1110.001"],
  "eventIds": ["uuid1", "uuid2"],
  "enrichment": { ... },
  "createdAt": "2026-05-27T10:05:00Z"
}
```

---

### PATCH /api/v1/alerts/{id}/status
**Auth**: Bearer **RBAC**: `AnalystOrAbove`
**Body**: `{ "status": "acknowledged" | "investigating" | "closed" | "false_positive" }`
**Response 200**: Updated alert object

---

### PATCH /api/v1/alerts/{id}/assign
**Auth**: Bearer **RBAC**: `AnalystOrAbove`
**Body**: `{ "analystId": "uuid" }`
**Response 200**: Updated alert object

---

### POST /api/v1/alerts/{id}/comment
**Auth**: Bearer **RBAC**: `AnalystOrAbove`
**Body**: `{ "comment": "Investigated — confirmed false positive from pen test" }`
**Response 201**: Comment persisted to incident timeline (if linked) or alert enrichment

---

## Incidents

### GET /api/v1/incidents
**Auth**: Bearer **RBAC**: `ViewerOrAbove`
**Query**: `?status=open&severityMin=50&assignedTo=uuid&page=1&pageSize=50`
**Response 200**: Paginated incident list

---

### GET /api/v1/incidents/{id}
**Auth**: Bearer **RBAC**: `ViewerOrAbove`
**Response 200**: Full incident with linked alerts (summary), MITRE techniques, AI analysis (if available)

---

### POST /api/v1/incidents
**Auth**: Bearer **RBAC**: `AnalystOrAbove`
**Body**:
```json
{
  "title": "Credential Harvesting Campaign on DC-01",
  "description": "...",
  "severity": 90,
  "alertIds": ["uuid1", "uuid2", "uuid3"],
  "assignTo": "uuid"
}
```
**Response 201**: Created incident

---

### PATCH /api/v1/incidents/{id}/status
**Auth**: Bearer **RBAC**: `AnalystOrAbove`
**Body**: `{ "status": "investigating" | "contained" | "resolved" | "closed", "notes": "..." }`
**Response 200**: Updated incident

---

### POST /api/v1/incidents/{id}/analyze
**Auth**: Bearer **RBAC**: `AnalystOrAbove`
**Response**: `text/event-stream` (Server-Sent Events)
```
data: {"type":"token","content":"Based on the "}
data: {"type":"token","content":"evidence..."}
data: {"type":"done","analysisId":"uuid"}
```

---

### GET /api/v1/incidents/{id}/timeline
**Auth**: Bearer **RBAC**: `ViewerOrAbove`
**Response 200**: Chronological timeline entries

---

## Detection Rules

### GET /api/v1/rules
**Auth**: Bearer **RBAC**: `ViewerOrAbove`
**Query**: `?status=active&tier=1&category=credential_access`
**Response 200**: Paginated rule list

---

### POST /api/v1/rules
**Auth**: Bearer **RBAC**: `AdminOnly`
**Body**: Full rule object with `rule_logic` DSL
**Response 201**: Created rule (status: `draft`)

---

### GET /api/v1/rules/{id}
**Auth**: Bearer **RBAC**: `ViewerOrAbove`
**Response 200**: Full rule object with false positive rate

---

### PUT /api/v1/rules/{id}
**Auth**: Bearer **RBAC**: `AdminOnly`
**Response 200**: Updated rule (version incremented automatically)

---

### PATCH /api/v1/rules/{id}/status
**Auth**: Bearer **RBAC**: `AdminOnly`
**Body**: `{ "status": "testing" | "active" | "deprecated" }`
**Response 200**: Updated rule

---

### DELETE /api/v1/rules/{id}
**Auth**: Bearer **RBAC**: `AdminOnly`
**Response 204**: Rule soft-deleted (status = `deprecated`, not removed from DB)

---

### POST /api/v1/rules/{id}/test
**Auth**: Bearer **RBAC**: `AdminOnly`
**Body**: `{ "lookbackHours": 24, "maxSampleMatches": 10 }`
**Response 200**:
```json
{
  "matchCount": 47,
  "projectedDailyAlerts": 12,
  "sampleMatches": [
    { "eventId": "uuid", "matchedAt": "...", "matchedFields": { ... } }
  ]
}
```

---

## Events (Log Explorer)

### GET /api/v1/events
**Auth**: Bearer **RBAC**: `ViewerOrAbove`
**Query**: `?agentId=uuid&eventType=process_creation&severityMin=0&from=2026-05-27T00:00:00Z&to=2026-05-27T23:59:59Z&search=powershell&page=1&pageSize=100`
**Response 200**: Paginated event list (normalized fields + raw_data)

---

### GET /api/v1/events/{id}
**Auth**: Bearer **RBAC**: `ViewerOrAbove`
**Response 200**: Full event with raw_data

---

## Audit Log

### GET /api/v1/audit
**Auth**: Bearer **RBAC**: `AdminOnly`
**Query**: `?actorId=uuid&resourceType=alert&from=...&to=...&page=1&pageSize=100`
**Response 200**: Paginated audit log entries

---

## SignalR Hubs

### /hubs/alerts

**Authentication**: JWT via `Authorization` header or `?access_token=` query param on upgrade

**Server → Client**:
```typescript
ReceiveAlert(alert: AlertDto): void
AlertUpdated(alert: AlertDto): void
AlertAcknowledged(payload: { alertId: string; analystId: string }): void
```

**Client → Server**:
```typescript
SubscribeToAlerts(minSeverity: number): Promise<void>
UnsubscribeFromAlerts(): Promise<void>
AcknowledgeAlert(alertId: string): Promise<void>
```

---

### /hubs/agents

**Authentication**: JWT required

**Server → Client**:
```typescript
AgentStatusChanged(agent: AgentStatusDto): void
ReceiveCommand(command: CommandDto): void   // agent-side only
```

**Client → Server** (admin/analyst only):
```typescript
SubscribeToAgentEvents(agentId: string): Promise<void>
```

---

## HTTP Status Code Policy

| Status | When |
|--------|------|
| 200 | Successful GET, PATCH |
| 201 | Successful POST (resource created) |
| 202 | Async operation accepted (event batch) |
| 204 | Successful DELETE or logout |
| 304 | Not Modified (policy polling) |
| 400 | Validation failure |
| 401 | Missing or invalid JWT, revoked token |
| 403 | Authenticated but insufficient role |
| 404 | Resource not found |
| 409 | Conflict (e.g., duplicate rule name) |
| 413 | Payload too large |
| 429 | Rate limit exceeded |
| 500 | Internal server error (never expose stack traces) |
