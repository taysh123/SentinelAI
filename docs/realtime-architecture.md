# SentinelAI — Realtime Architecture

## Overview

SentinelAI uses ASP.NET Core SignalR as the realtime transport layer for delivering security alerts and agent status changes to connected analyst browsers. The architecture is designed to:

- Deliver alerts to the browser within 1 second of alert generation
- Scale across multiple API pods via Redis backplane
- Filter alert delivery by analyst RBAC permissions and subscription preferences
- Deduplicate alerts to prevent flooding during detection storms
- Gracefully degrade when WebSocket is unavailable (SSE and long-poll fallbacks)

---

## Component Diagram

```
┌─────────────────────────────────────────────────────────────────┐
│  RabbitMQ                                                         │
│  alerts.fanout exchange                                           │
│       │                                                           │
│       ▼                                                           │
│  alerts.stream queue                                              │
└───────┬─────────────────────────────────────────────────────────┘
        │
        ▼
┌───────────────────────────────┐
│  AlertStreamConsumer          │         ┌────────────────────┐
│  (ASP.NET Core BackgroundSvc) │         │  Redis Backplane   │
│                               │◄───────►│  (SignalR groups,  │
│  1. Check Redis dedup         │         │   message routing) │
│  2. Map to AlertDto           │         └────────────────────┘
│  3. Route to Hub group        │
│  4. IHubContext.Clients       │         ┌────────────────────┐
│     .Group(...).SendAsync     │────────►│  AlertHub          │
└───────────────────────────────┘         │  /hubs/alerts      │
                                          └────────┬───────────┘
                                                   │
                                     ┌─────────────▼───────────────┐
                                     │  Browser Clients             │
                                     │  - Analyst A (Critical+)     │
                                     │  - Analyst B (All)           │
                                     │  - Viewer C (Read-only)      │
                                     └─────────────────────────────┘
```

---

## SignalR Hub Design

### AlertHub

```
Endpoint: /hubs/alerts
Authentication: JWT required on WebSocket upgrade
```

**Server → Client methods**:

| Method | Payload | Description |
|--------|---------|-------------|
| `ReceiveAlert` | `AlertDto` | New alert dispatched |
| `AlertUpdated` | `AlertDto` | Alert status/assignment changed |
| `AlertAcknowledged` | `{ alertId, analystId }` | Alert acknowledged by any analyst |

**Client → Server methods**:

| Method | Arguments | Description |
|--------|-----------|-------------|
| `SubscribeToAlerts` | `severityFilter: int` | Join severity group (min severity threshold) |
| `UnsubscribeFromAlerts` | — | Leave all severity groups |
| `AcknowledgeAlert` | `alertId: string` | Acknowledge alert (requires analyst role) |

### AgentCommandHub

```
Endpoint: /hubs/agents
Authentication: JWT required (agent role OR admin/analyst)
```

**Server → Client methods**:

| Method | Payload | Description |
|--------|---------|-------------|
| `AgentStatusChanged` | `AgentStatusDto` | Agent online/offline/degraded |
| `ReceiveCommand` | `CommandDto` | Command for agent to execute (agent-side) |

**Client → Server methods**:

| Method | Arguments | Description |
|--------|-----------|-------------|
| `SubscribeToAgentEvents` | `agentId: string` | Admin subscribes to specific agent's status |

---

## Group Routing Strategy

Analysts subscribe to severity groups. The `AlertStreamConsumer` routes each alert to the appropriate groups based on the alert's severity score.

### Group Names

```
alerts:severity:critical    (score >= 0.85)
alerts:severity:high        (score >= 0.70)
alerts:severity:medium      (score >= 0.50)
alerts:severity:all         (all alerts)
```

When an analyst calls `SubscribeToAlerts(severityFilter: 70)`, they join group `alerts:severity:high`. All alerts scored ≥ 0.70 are published to this group.

**Analyst severity subscription mapping**:
- `admin` role: default subscription to `alerts:severity:all`
- `analyst` role: default subscription to `alerts:severity:medium`
- `viewer` role: receives `alerts:severity:critical` only (read-only via REST, not realtime by default)

```csharp
[HubMethodName("SubscribeToAlerts")]
public async Task SubscribeToAlerts(int minSeverity)
{
    // Validate role — viewers cannot subscribe below critical
    var role = Context.User.GetRole();
    if (role == Role.Viewer && minSeverity < 85)
        minSeverity = 85;

    // Leave all previous groups
    await Groups.RemoveFromGroupAsync(Context.ConnectionId, "alerts:severity:all");
    await Groups.RemoveFromGroupAsync(Context.ConnectionId, "alerts:severity:high");
    await Groups.RemoveFromGroupAsync(Context.ConnectionId, "alerts:severity:medium");
    await Groups.RemoveFromGroupAsync(Context.ConnectionId, "alerts:severity:critical");

    // Join appropriate groups (subscribe to this severity AND all higher ones)
    var groups = GetGroupsForMinSeverity(minSeverity);
    foreach (var group in groups)
        await Groups.AddToGroupAsync(Context.ConnectionId, group);
}
```

---

## Alert Deduplication

The `AlertStreamConsumer` checks Redis before dispatching via SignalR to prevent analysts from being flooded by duplicate alerts during detection engine storms.

**Deduplication window**: 5 minutes

**Key pattern**: `alert:dedup:stream:{fingerprint}`

```
1. Compute fingerprint = SHA256(ruleId + agentId + sourceIp + eventType)
2. SETNX alert:dedup:stream:{fingerprint} "1" EX 300
3. If key already existed (SETNX returned 0):
   - INCR alert:dedup:count:{fingerprint}
   - Do NOT dispatch via SignalR
   - Do update the existing alert's deduplicated_count in DB
4. If key was new (SETNX returned 1):
   - Dispatch via SignalR normally
```

After the 5-minute window, if the duplicate count > 1, a single summary alert is dispatched:
`"15 duplicate events suppressed for [rule name]"`

---

## Redis Backplane

Enables SignalR to broadcast across multiple API pod instances.

**Configuration**:
```csharp
builder.Services.AddSignalR()
    .AddStackExchangeRedis(connectionString, options => {
        options.Configuration.ChannelPrefix = RedisChannel.Literal("sentinelai");
    });
```

**How it works**:
1. Pod A receives alert from RabbitMQ consumer
2. Pod A calls `IHubContext.Clients.Group("alerts:severity:high").SendAsync(...)`
3. SignalR serializes the message and publishes to Redis pub/sub channel `sentinelai:alerts:severity:high`
4. Pods B and C subscribe to that Redis channel, receive the message, and forward to their locally connected clients in that group

This means analysts connected to any pod receive the alert within ~10ms of Pod A publishing to Redis.

---

## Connection Authentication

SignalR WebSocket connections authenticate via JWT on the upgrade handshake.

The browser passes the JWT either:
- As `Authorization: Bearer {token}` header (preferred)
- As `?access_token={token}` query parameter (required for some WebSocket clients)

ASP.NET Core SignalR configuration:
```csharp
options.Events = new JwtBearerEvents
{
    OnMessageReceived = context =>
    {
        var accessToken = context.Request.Query["access_token"];
        var path = context.HttpContext.Request.Path;
        if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
            context.Token = accessToken;
        return Task.CompletedTask;
    }
};
```

**Connection cleanup**: When a client disconnects, `OnDisconnectedAsync` removes all group memberships. Reconnection requires re-subscribing.

---

## Frontend SignalR Client

Managed in `frontend/src/lib/signalr/alertConnection.ts`:

```typescript
// Connection lifecycle: singleton per browser session
let connection: HubConnection | null = null;

export function getAlertConnection(token: string): HubConnection {
  if (!connection) {
    connection = new HubConnectionBuilder()
      .withUrl('/hubs/alerts', {
        accessTokenFactory: () => token,
      })
      .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
      .configureLogging(LogLevel.Warning)
      .build();
  }
  return connection;
}
```

**Reconnect strategy**: exponential backoff (0s, 2s, 5s, 10s, 30s). After the 5th attempt, surfaces a "Connection lost" banner in the UI; continues retrying in background.

**React hook**:
```typescript
// hooks/useAlertStream.ts
export function useAlertStream(onAlert: (alert: AlertDto) => void) {
  useEffect(() => {
    const conn = getAlertConnection(getAccessToken());
    conn.on('ReceiveAlert', onAlert);
    conn.start().catch(console.error);
    return () => { conn.off('ReceiveAlert', onAlert); };
  }, []);
}
```

---

## Latency Budget

| Stage | Budget |
|-------|--------|
| Alert generated (RabbitMQ published) | t=0 |
| `alerts.stream` queue consumer read | +50ms |
| Redis dedup check | +2ms |
| `IHubContext.SendAsync` called | +5ms |
| Redis backplane pub/sub | +5ms |
| Browser client receives message | +10ms |
| **Total P99 target** | **< 500ms** |

---

## Graceful Degradation

SignalR automatically negotiates the best transport:
1. WebSocket (preferred, required for <500ms latency)
2. Server-Sent Events (acceptable for <2s latency)
3. Long Polling (fallback, 2-30s latency)

For security event dashboards, analysts should use modern browsers that support WebSocket. The UI displays the active transport type in the status bar for diagnostics.

---

## Monitoring

- Metric: `signalr_connections_active` — active WebSocket connections per pod
- Metric: `signalr_messages_sent_total` — alert messages dispatched per minute
- Metric: `alerts_deduplicated_total` — deduplication rate (high rate indicates detection storm or misconfigured agent)
- Alert: if `signalr_connections_active` drops to 0 unexpectedly → Redis backplane connectivity issue
