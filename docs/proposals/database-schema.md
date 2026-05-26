# SentinelAI — Database Schema Proposal

## PostgreSQL Schema

All tables use `gen_random_uuid()` for primary keys. All timestamps are `TIMESTAMPTZ` (timezone-aware).

---

## Core Tables

### agents

```sql
CREATE TABLE agents (
    id              UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    host_id         TEXT NOT NULL UNIQUE,
    hostname        VARCHAR(255),
    ip_address      INET,
    os_type         VARCHAR(50),
    os_version      VARCHAR(100),
    agent_version   VARCHAR(20),
    policy_version  INT NOT NULL DEFAULT 1,
    status          VARCHAR(20) NOT NULL DEFAULT 'pending',
    -- pending | healthy | degraded | offline | decommissioned
    secret_hash     TEXT NOT NULL,          -- HMAC-SHA256 hash of agent secret
    last_heartbeat  TIMESTAMPTZ,
    registered_at   TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    registered_by   UUID                    -- User ID of admin who created enrollment token
);

CREATE INDEX idx_agents_status ON agents(status);
CREATE INDEX idx_agents_last_heartbeat ON agents(last_heartbeat);
CREATE INDEX idx_agents_host_id ON agents(host_id);
```

### security_events (partitioned)

```sql
CREATE TABLE security_events (
    id              UUID NOT NULL DEFAULT gen_random_uuid(),
    agent_id        UUID NOT NULL,          -- No FK on partitioned table (constraint overhead)
    event_type      VARCHAR(100) NOT NULL,
    -- process_creation | network_connection | auth_failure | auth_success
    -- file_operation | registry_change | dns_query | scheduled_task
    occurred_at     TIMESTAMPTZ NOT NULL,
    ingested_at     TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    severity        INT NOT NULL DEFAULT 0, -- 0-100
    raw_data        JSONB NOT NULL,         -- Original event payload
    normalized      JSONB,                  -- Extracted common fields
    fingerprint     TEXT NOT NULL,          -- SHA-256 of key dedup fields
    source_ip       INET,
    dest_ip         INET,
    source_user     TEXT,
    source_host     TEXT,
    process_name    TEXT,                   -- Extracted for fast filtering
    PRIMARY KEY (id, occurred_at)           -- Composite PK required for partitioning
) PARTITION BY RANGE (occurred_at);

-- Create monthly partitions (add new partition before month start)
CREATE TABLE security_events_2026_05 PARTITION OF security_events
    FOR VALUES FROM ('2026-05-01') TO ('2026-06-01');
CREATE TABLE security_events_2026_06 PARTITION OF security_events
    FOR VALUES FROM ('2026-06-01') TO ('2026-07-01');

-- Indexes on each partition (PostgreSQL propagates to partitions)
CREATE INDEX idx_events_agent_time   ON security_events(agent_id, occurred_at DESC);
CREATE INDEX idx_events_type_time    ON security_events(event_type, occurred_at DESC);
CREATE INDEX idx_events_severity     ON security_events(severity DESC, occurred_at DESC);
CREATE INDEX idx_events_fingerprint  ON security_events(fingerprint);
CREATE INDEX idx_events_source_ip    ON security_events(source_ip);
CREATE INDEX idx_events_user         ON security_events(source_user) WHERE source_user IS NOT NULL;
CREATE INDEX idx_events_normalized   ON security_events USING GIN(normalized);
```

### detection_rules

```sql
CREATE TABLE detection_rules (
    id                  UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    name                VARCHAR(255) NOT NULL UNIQUE,
    description         TEXT,
    version             INT NOT NULL DEFAULT 1,
    rule_logic          JSONB NOT NULL,         -- Rule DSL (see detection-engine-design.md)
    sigma_rule          TEXT,                    -- Sigma format (optional, for portability)
    mitre_techniques    TEXT[] NOT NULL DEFAULT '{}',
    severity            INT NOT NULL,            -- 0-100
    category            VARCHAR(100),
    -- credential_access | execution | lateral_movement | defense_evasion
    -- discovery | collection | exfiltration | command_and_control | impact
    tier                INT NOT NULL DEFAULT 2,  -- 1 | 2 | 3
    status              VARCHAR(20) NOT NULL DEFAULT 'draft',
    -- draft | testing | active | deprecated
    false_positive_rate FLOAT NOT NULL DEFAULT 0.0,
    created_by          UUID,
    created_at          TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at          TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_rules_status ON detection_rules(status);
CREATE INDEX idx_rules_tier   ON detection_rules(tier) WHERE status = 'active';
```

### alerts

```sql
CREATE TABLE alerts (
    id                  UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    rule_id             UUID REFERENCES detection_rules(id) ON DELETE SET NULL,
    agent_id            UUID REFERENCES agents(id) ON DELETE SET NULL,
    event_ids           UUID[],                  -- Triggering event IDs
    alert_type          VARCHAR(50) NOT NULL,
    -- atomic | temporal | behavioral | correlation
    title               VARCHAR(500) NOT NULL,
    description         TEXT,
    severity            INT NOT NULL,            -- 0-100 (from rule at fire time)
    threat_score        FLOAT,                   -- 0.0-1.0 (computed by ThreatScoring)
    mitre_techniques    TEXT[] NOT NULL DEFAULT '{}',
    status              VARCHAR(30) NOT NULL DEFAULT 'new',
    -- new | acknowledged | investigating | closed | false_positive
    assigned_to         UUID REFERENCES users(id) ON DELETE SET NULL,
    enrichment          JSONB,                   -- Asset context, CTI data, score breakdown
    fingerprint         TEXT NOT NULL,
    deduplicated_count  INT NOT NULL DEFAULT 1,
    source_ip           INET,
    source_user         TEXT,
    created_at          TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at          TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_alerts_status_severity ON alerts(status, severity DESC, created_at DESC);
CREATE INDEX idx_alerts_rule            ON alerts(rule_id);
CREATE INDEX idx_alerts_agent           ON alerts(agent_id);
CREATE INDEX idx_alerts_fingerprint     ON alerts(fingerprint);
CREATE INDEX idx_alerts_threat_score    ON alerts(threat_score DESC) WHERE status = 'new';
CREATE INDEX idx_alerts_assigned        ON alerts(assigned_to) WHERE assigned_to IS NOT NULL;
```

### incidents

```sql
CREATE TABLE incidents (
    id                  UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    title               VARCHAR(500) NOT NULL,
    description         TEXT,
    severity            INT NOT NULL,
    status              VARCHAR(30) NOT NULL DEFAULT 'open',
    -- open | investigating | contained | resolved | closed
    assigned_to         UUID REFERENCES users(id) ON DELETE SET NULL,
    alert_ids           UUID[] NOT NULL,
    mitre_techniques    TEXT[] NOT NULL DEFAULT '{}',
    ai_analysis         TEXT,                    -- Claude-generated analysis
    ai_analyzed_at      TIMESTAMPTZ,
    root_cause          TEXT,
    resolution_notes    TEXT,
    created_at          TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at          TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    resolved_at         TIMESTAMPTZ
);

CREATE INDEX idx_incidents_status   ON incidents(status, severity DESC);
CREATE INDEX idx_incidents_assigned ON incidents(assigned_to) WHERE assigned_to IS NOT NULL;
```

### incident_timeline

```sql
CREATE TABLE incident_timeline (
    id          UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    incident_id UUID NOT NULL REFERENCES incidents(id) ON DELETE CASCADE,
    actor_id    UUID,                            -- NULL for system events
    actor_type  VARCHAR(20) NOT NULL DEFAULT 'system',
    -- user | system | ai
    action      VARCHAR(255) NOT NULL,
    detail      JSONB,
    occurred_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_timeline_incident ON incident_timeline(incident_id, occurred_at ASC);
```

---

## Auth Tables

### users

```sql
CREATE TABLE users (
    id            UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    email         VARCHAR(255) NOT NULL UNIQUE,
    password_hash TEXT NOT NULL,                -- bcrypt, cost factor 12
    full_name     VARCHAR(255),
    role          VARCHAR(50) NOT NULL DEFAULT 'analyst',
    -- admin | analyst | viewer | agent
    is_active     BOOLEAN NOT NULL DEFAULT TRUE,
    failed_logins INT NOT NULL DEFAULT 0,
    locked_until  TIMESTAMPTZ,
    last_login    TIMESTAMPTZ,
    created_at    TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at    TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
```

### refresh_tokens

```sql
CREATE TABLE refresh_tokens (
    id           UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id      UUID NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    token_hash   TEXT NOT NULL UNIQUE,          -- HMAC-SHA256 of the token value
    family_id    UUID NOT NULL,                 -- Token rotation family (reuse = revoke all)
    expires_at   TIMESTAMPTZ NOT NULL,
    revoked      BOOLEAN NOT NULL DEFAULT FALSE,
    revoked_at   TIMESTAMPTZ,
    issued_at    TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    user_agent   TEXT,
    ip_address   INET
);

CREATE INDEX idx_tokens_user   ON refresh_tokens(user_id, revoked);
CREATE INDEX idx_tokens_family ON refresh_tokens(family_id);
```

### enrollment_tokens (agent registration)

```sql
CREATE TABLE enrollment_tokens (
    id          UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    token_hash  TEXT NOT NULL UNIQUE,
    created_by  UUID NOT NULL REFERENCES users(id),
    used        BOOLEAN NOT NULL DEFAULT FALSE,
    used_at     TIMESTAMPTZ,
    used_by     UUID REFERENCES agents(id),
    expires_at  TIMESTAMPTZ NOT NULL,
    created_at  TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
```

---

## Audit Table

### audit_log

```sql
CREATE TABLE audit_log (
    id            UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    actor_id      UUID,
    actor_type    VARCHAR(30) NOT NULL DEFAULT 'system',
    -- user | agent | system
    action        VARCHAR(255) NOT NULL,
    resource_type VARCHAR(100),
    resource_id   TEXT,
    metadata      JSONB,
    ip_address    INET,
    occurred_at   TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- Append-only: no UPDATE or DELETE ever executed against this table
CREATE INDEX idx_audit_actor      ON audit_log(actor_id, occurred_at DESC);
CREATE INDEX idx_audit_resource   ON audit_log(resource_type, resource_id);
CREATE INDEX idx_audit_time       ON audit_log(occurred_at DESC);
```

---

## Reference Tables

### mitre_techniques

```sql
CREATE TABLE mitre_techniques (
    technique_id        VARCHAR(20) PRIMARY KEY,  -- T1059.001
    name                VARCHAR(255) NOT NULL,
    tactic              VARCHAR(100),
    detectability_score INT NOT NULL DEFAULT 50,   -- 0-100; higher = easier to detect
    description         TEXT,
    last_updated        DATE NOT NULL DEFAULT CURRENT_DATE
);
```

---

## Redis Key Design

```
# Alert deduplication (TTL: 5 min)
alert:dedup:stream:{fingerprint}         → "1"

# Detection sliding window (TTL: window_seconds × 2)
detection:window:{agentId}:{eventType}:{groupValue}:{bucket}  → INT (INCR)

# Detection port scan HyperLogLog (TTL: 5 min)
detection:portscan:{agentId}:{sourceIp}:{minuteBucket}        → HLL (PFADD)

# Agent heartbeat tracking (TTL: 15 min)
agent:heartbeat:{agentId}                → unix_timestamp

# JWT blacklist on logout (TTL: remaining token lifetime)
auth:jti:blacklist:{jti}                 → "1"

# User account lockout (TTL: lockout_duration)
auth:lockout:{userId}                    → failed_count

# Threat scoring prevalence baselines (TTL: 25h, refreshed daily)
scoring:baseline:{techniqueId}:{envId}   → FLOAT (daily_avg)

# Detection rule cache (no TTL — invalidated on rule change)
rules:active:tier1                       → JSON array of Tier 1 rules
rules:active:tier2                       → JSON array of Tier 2 rules
rules:active:tier3                       → JSON array of Tier 3 rules

# SignalR backplane (managed by Redis SignalR provider)
sentinelai:*                             → managed by AddStackExchangeRedis
```

---

## RabbitMQ Exchange & Queue Topology

```json
{
  "exchanges": [
    {
      "name": "events.topic",
      "type": "topic",
      "durable": true
    },
    {
      "name": "alerts.fanout",
      "type": "fanout",
      "durable": true
    },
    {
      "name": "commands.direct",
      "type": "direct",
      "durable": true
    }
  ],
  "queues": [
    { "name": "events.normalize",       "durable": true, "arguments": { "x-max-priority": 5 } },
    { "name": "events.detect.tier1",    "durable": true, "arguments": { "x-max-priority": 10 } },
    { "name": "events.detect.tier2",    "durable": true },
    { "name": "alerts.persist",         "durable": true },
    { "name": "alerts.score",           "durable": true },
    { "name": "alerts.stream",          "durable": true }
  ],
  "bindings": [
    { "source": "events.topic",  "destination": "events.normalize",    "routing_key": "events.raw.#" },
    { "source": "events.topic",  "destination": "events.detect.tier1", "routing_key": "events.normalized.tier1" },
    { "source": "events.topic",  "destination": "events.detect.tier2", "routing_key": "events.normalized.#" },
    { "source": "alerts.fanout", "destination": "alerts.persist",      "routing_key": "" },
    { "source": "alerts.fanout", "destination": "alerts.score",        "routing_key": "" },
    { "source": "alerts.fanout", "destination": "alerts.stream",       "routing_key": "" }
  ]
}
```

---

## Data Retention Policy

| Table | Hot Retention | Archive |
|-------|--------------|---------|
| `security_events` | 90 days (monthly partitions dropped) | S3/blob cold storage |
| `alerts` | Indefinite (small volume) | — |
| `incidents` | Indefinite | — |
| `audit_log` | 1 year hot | Archive |
| `refresh_tokens` | Auto-expired rows | Nightly cleanup job |
| Redis keys | Per-key TTL | — |
