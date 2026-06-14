# SentinelAI — System Architecture

## Overview

SentinelAI is a production-grade, AI-powered Security Operations Center (SOC) platform built as a **modular monolith** with clear bounded context boundaries, event-driven communication, and realtime streaming. The architecture is explicitly designed to support future extraction of individual contexts into independent microservices without requiring a rewrite.

The system monitors security events from distributed endpoint agents, normalizes and routes events through a queue-based pipeline, evaluates them against a multi-tier detection engine, scores resulting alerts using a composite threat model, and delivers alerts to SOC analysts via realtime streaming.

```mermaid
flowchart LR
    A[Endpoint Agent<br/>HMAC-signed NDJSON] -->|POST /events| ING[Ingestion<br/>validate + normalize]
    ING --> MQ{{RabbitMQ<br/>MassTransit}}
    MQ --> DET[Detection<br/>4 detectors]
    DET --> SCO[Threat Scoring<br/>+ MITRE ATT&CK]
    SCO --> ALR[Alerts<br/>persist + dedup]
    ALR --> MQ
    MQ --> HUB[(SignalR<br/>AlertHub / IncidentHub)]
    HUB --> UI[Next.js SOC Dashboard]

    DET <-->|window state| REDIS[(Redis)]
    HUB <-->|backplane| REDIS
    ALR --> PG[(PostgreSQL)]
    ING --> PG
    INC[Incidents] --> PG
    UI -->|REST| API[ASP.NET Core API]
    API --> INC
    API --> AI[AiAnalysis<br/>mock · user-keyed later]
    API --> AUTH[Auth<br/>RS256 JWT · Google OIDC]

    classDef store fill:#0b3d4d,stroke:#22d3ee,color:#e6edf3;
    class REDIS,PG store;
```

> A rendered, higher-fidelity version is in
> [`docs/portfolio/screenshots/github/11-architecture-overview.png`](portfolio/screenshots/github/11-architecture-overview.png).

---

## Architecture Principles

1. **Modular monolith first** — single deployable unit, independently understandable bounded contexts
2. **Event-driven communication** — contexts communicate via RabbitMQ integration events, not direct calls
3. **Queue-based ingestion** — agent events are never processed synchronously in the HTTP request path
4. **Realtime streaming** — SignalR delivers alerts to connected analysts with sub-second latency
5. **Secure by default** — every boundary is authenticated; no trust between agent and platform without JWT + HMAC
6. **Clean dependency direction** — Domain ← Application ← Infrastructure; SharedKernel has no business logic
7. **Observability built in** — structured logging, correlation IDs, audit log on every mutation

---

## System Components

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                          SentinelAI Platform                                 │
│                                                                               │
│  ┌──────────────┐    ┌──────────────────────────────────────────────────┐   │
│  │  Next.js UI  │◄──►│            ASP.NET Core API Host                  │   │
│  │  (Browser)   │    │  ┌─────────┐ ┌──────────┐ ┌───────────────────┐ │   │
│  └──────────────┘    │  │  Auth   │ │  Alerts  │ │    Detection      │ │   │
│                       │  │ Module  │ │  Module  │ │    Module         │ │   │
│  ┌──────────────┐    │  └─────────┘ └──────────┘ └───────────────────┘ │   │
│  │ SignalR Hub  │◄──►│  ┌─────────┐ ┌──────────┐ ┌───────────────────┐ │   │
│  │ (WebSocket)  │    │  │ Agents  │ │Incidents │ │  ThreatScoring    │ │   │
│  └──────────────┘    │  │ Module  │ │  Module  │ │  Module           │ │   │
│                       │  └─────────┘ └──────────┘ └───────────────────┘ │   │
│  ┌──────────────┐    │  ┌─────────┐ ┌──────────┐ ┌───────────────────┐ │   │
│  │  Endpoint    │───►│  │Ingestion│ │AiAnalysis│ │   SharedKernel    │ │   │
│  │  Agents      │    │  │ Module  │ │  Module  │ │   (interfaces)    │ │   │
│  └──────────────┘    │  └─────────┘ └──────────┘ └───────────────────┘ │   │
│                       └──────────────────────────────────────────────────┘   │
│                                          │                                    │
│                       ┌──────────────────┼───────────────────┐               │
│                        ▼                 ▼                    ▼               │
│                   ┌─────────┐    ┌────────────┐    ┌──────────────┐          │
│                   │ PostgreSQL│   │  RabbitMQ  │    │    Redis     │          │
│                   │ (primary) │   │  (events,  │    │  (cache,     │          │
│                   └─────────┘    │   alerts,  │    │   state,     │          │
│                                  │  commands) │    │   dedup)     │          │
│                                  └────────────┘    └──────────────┘          │
└─────────────────────────────────────────────────────────────────────────────┘
```

---

## Technology Decisions

### Backend: ASP.NET Core 8

**Why**: Mature, high-performance, native SignalR support, first-class DI, excellent RabbitMQ and Redis client libraries. `.NET 8` LTS provides stability for a production security platform.

**Pattern**: Modular monolith. Each bounded context is a separate C# project (`SentinelAI.Modules/{Context}/`) that registers its own services, EF Core DbContext, and RabbitMQ consumers via `IServiceCollection` extension methods. The API host (`SentinelAI.Api`) references all modules but contains no business logic.

### Frontend: Next.js 14+ (App Router)

**Why**: SSR/SSG capabilities for initial dashboard load, server components for non-realtime data, client components for SignalR-driven realtime feeds. TypeScript throughout for type safety on API response shapes.

### Message Queue: RabbitMQ

**Why**: Topic and fanout exchange types map cleanly to the event routing requirements. Events flow through `events.topic` exchange; alerts broadcast via `alerts.fanout` to multiple consumers (persist, score, stream) simultaneously. Native .NET client via MassTransit or `RabbitMQ.Client`.

**Exchange topology**:
- `events.topic` — routes raw and normalized events to processing queues
- `alerts.fanout` — broadcasts generated alerts to all alert consumers in parallel
- `commands.direct` — delivers platform-to-agent commands to per-agent queues

### Cache / State: Redis

**Why**: Sub-millisecond latency for detection sliding windows, alert deduplication fingerprints, agent heartbeat tracking, and SignalR backplane group state. Lua scripts provide atomic increment-and-read for window-based detection without race conditions.

### Primary DB: PostgreSQL

**Why**: Strong JSONB support for raw event storage, native UUID and INET types, range partitioning for `security_events` by month, array columns for `mitre_techniques` and `event_ids`, and robust index types (GIN for JSONB, BTree for time+severity composite queries).

### Realtime: SignalR

**Why**: Native to ASP.NET Core, supports WebSocket with SSE and long-poll fallback, first-class group routing, Redis backplane for horizontal scaling. Analysts subscribe to alert groups by severity level; the hub filters by RBAC claims before delivery.

---

## Data Flow Summary

```
Agent submits event batch
  → API validates JWT + HMAC
  → Enqueues to RabbitMQ events.topic (events.raw.*)
  → HTTP 202 Accepted immediately

NormalizationConsumer
  → Reads events.normalize queue
  → Maps to internal schema, computes fingerprint, enriches context
  → Persists to security_events (PostgreSQL, partitioned)
  → Publishes to events.normalized routing key

DetectionEngine consumers (Tier 1/2/3)
  → Evaluate rules against normalized event + Redis sliding window state
  → On match: publish AlertGenerated to alerts.fanout exchange

Alert consumers (parallel)
  → AlertPersistConsumer: INSERT into alerts, Redis dedup check
  → ThreatScoringConsumer: compute composite score, UPDATE alert
  → AlertStreamConsumer: SignalR broadcast to subscribed analysts
```

---

## Scalability Path

The modular monolith is structured so that any bounded context can be extracted into a standalone service by:
1. Moving the context's project to its own repository
2. Replacing in-process `IEventBus` calls with RabbitMQ consumer/publisher (already the communication pattern)
3. Pointing the API host at the new service via HTTP or gRPC

This path does not require rewriting business logic, only reconfiguring the service registration and transport.

**Horizontal scaling** within the monolith is supported today via:
- Stateless API pods (all state in PostgreSQL/Redis)
- Redis SignalR backplane (alerts fan out across pods)
- RabbitMQ competing consumers (multiple Detection pods consume from the same queue)

---

## Observability

- Structured logging: Serilog → stdout (JSON) → collected by container log driver
- Correlation IDs: `X-Correlation-ID` header propagated through all log entries and RabbitMQ message headers
- Health endpoints: `/health` (liveness) and `/health/ready` (readiness, checks DB + Redis + RabbitMQ)
- Metrics: Prometheus endpoint at `/metrics` (future: OpenTelemetry integration)
- Audit log: every mutation to alerts, incidents, rules, agents, users writes to `audit_log` table

---

## Future Extensibility

| Capability | Integration Point |
|-----------|------------------|
| Elasticsearch | Replace PostgreSQL log queries with ES for full-text search and aggregations |
| OpenTelemetry | Replace Serilog/metrics with OTEL SDK, export to Jaeger/Grafana Tempo |
| STIX/TAXII | ThreatIntelligence bounded context consumes external CTI feeds |
| Kubernetes | Each bounded context becomes a Deployment; RabbitMQ and Redis already external |
| Ollama / Local LLM | AiAnalysis module swaps Claude API client for local Ollama client via same interface |
| SOAR Playbooks | AutomationQueue consumer triggers external webhook/playbook on high-severity alerts |
