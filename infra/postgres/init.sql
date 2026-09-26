-- ============================================================
-- SentinelAI — PostgreSQL Schema Bootstrap
-- Applied once on first container start via docker-entrypoint-initdb.d
-- ============================================================

-- Extensions
CREATE EXTENSION IF NOT EXISTS "pgcrypto";

-- ============================================================
-- AUTH
-- ============================================================

CREATE TABLE users (
    id              UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    email           VARCHAR(255) NOT NULL UNIQUE,
    -- Nullable: external (Google) users have no local password.
    password_hash   TEXT,
    full_name       VARCHAR(255),
    role            VARCHAR(50)  NOT NULL DEFAULT 'analyst',
    -- 'local' for password accounts, 'google' for Google sign-in (signup+login).
    auth_provider   VARCHAR(20)  NOT NULL DEFAULT 'local',
    google_sub      TEXT UNIQUE,
    is_active       BOOLEAN      NOT NULL DEFAULT TRUE,
    failed_logins   INT          NOT NULL DEFAULT 0,
    locked_until    TIMESTAMPTZ,
    last_login      TIMESTAMPTZ,
    created_at      TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at      TIMESTAMPTZ  NOT NULL DEFAULT NOW()
);

CREATE TABLE refresh_tokens (
    id          UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id     UUID        NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    token_hash  TEXT        NOT NULL UNIQUE,
    family_id   UUID        NOT NULL,
    expires_at  TIMESTAMPTZ NOT NULL,
    revoked     BOOLEAN     NOT NULL DEFAULT FALSE,
    revoked_at  TIMESTAMPTZ,
    issued_at   TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    user_agent  TEXT,
    ip_address  INET
);

CREATE INDEX idx_refresh_tokens_user   ON refresh_tokens(user_id, revoked);
CREATE INDEX idx_refresh_tokens_family ON refresh_tokens(family_id);

-- ============================================================
-- AGENTS
-- ============================================================

CREATE TABLE agents (
    id              UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    host_id         TEXT         NOT NULL UNIQUE,
    hostname        VARCHAR(255),
    ip_address      INET,
    os_type         VARCHAR(50),
    os_version      VARCHAR(100),
    agent_version   VARCHAR(20),
    policy_version  INT          NOT NULL DEFAULT 1,
    status          VARCHAR(20)  NOT NULL DEFAULT 'pending',
    secret_hash     TEXT         NOT NULL DEFAULT '',
    last_heartbeat  TIMESTAMPTZ,
    registered_at   TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    registered_by   UUID         REFERENCES users(id) ON DELETE SET NULL
);

CREATE INDEX idx_agents_status         ON agents(status);
CREATE INDEX idx_agents_last_heartbeat ON agents(last_heartbeat);

CREATE TABLE enrollment_tokens (
    id          UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    token_hash  TEXT        NOT NULL UNIQUE,
    created_by  UUID        NOT NULL REFERENCES users(id),
    used        BOOLEAN     NOT NULL DEFAULT FALSE,
    used_at     TIMESTAMPTZ,
    used_by     UUID        REFERENCES agents(id),
    expires_at  TIMESTAMPTZ NOT NULL,
    created_at  TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- ============================================================
-- DETECTION RULES
-- ============================================================

CREATE TABLE detection_rules (
    id                  UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    name                VARCHAR(255) NOT NULL UNIQUE,
    description         TEXT,
    version             INT          NOT NULL DEFAULT 1,
    rule_logic          JSONB        NOT NULL DEFAULT '{}',
    sigma_rule          TEXT,
    mitre_techniques    TEXT[]       NOT NULL DEFAULT '{}',
    severity            INT          NOT NULL DEFAULT 50,
    category            VARCHAR(100),
    tier                INT          NOT NULL DEFAULT 2,
    status              VARCHAR(20)  NOT NULL DEFAULT 'draft',
    false_positive_rate FLOAT        NOT NULL DEFAULT 0.0,
    created_by          UUID         REFERENCES users(id) ON DELETE SET NULL,
    created_at          TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at          TIMESTAMPTZ  NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_rules_status ON detection_rules(status);
CREATE INDEX idx_rules_tier   ON detection_rules(tier) WHERE status = 'active';

-- ============================================================
-- SECURITY EVENTS (partitioned by month)
-- ============================================================

CREATE TABLE security_events (
    id           UUID        NOT NULL DEFAULT gen_random_uuid(),
    agent_id     UUID        NOT NULL,
    event_type   VARCHAR(100) NOT NULL,
    occurred_at  TIMESTAMPTZ NOT NULL,
    ingested_at  TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    severity     INT         NOT NULL DEFAULT 0,
    raw_data     JSONB       NOT NULL DEFAULT '{}',
    normalized   JSONB,
    fingerprint  TEXT        NOT NULL DEFAULT '',
    source_ip    INET,
    dest_ip      INET,
    source_user  TEXT,
    source_host  TEXT,
    process_name TEXT,
    PRIMARY KEY (id, occurred_at)
) PARTITION BY RANGE (occurred_at);

-- Monthly partitions — add new partition before month start
CREATE TABLE security_events_2026_05 PARTITION OF security_events
    FOR VALUES FROM ('2026-05-01') TO ('2026-06-01');

CREATE TABLE security_events_2026_06 PARTITION OF security_events
    FOR VALUES FROM ('2026-06-01') TO ('2026-07-01');

CREATE TABLE security_events_2026_07 PARTITION OF security_events
    FOR VALUES FROM ('2026-07-01') TO ('2026-08-01');

CREATE TABLE security_events_2026_08 PARTITION OF security_events
    FOR VALUES FROM ('2026-08-01') TO ('2026-09-01');

CREATE TABLE security_events_2026_09 PARTITION OF security_events
    FOR VALUES FROM ('2026-09-01') TO ('2026-10-01');

CREATE TABLE security_events_2026_10 PARTITION OF security_events
    FOR VALUES FROM ('2026-10-01') TO ('2026-11-01');

CREATE TABLE security_events_2026_11 PARTITION OF security_events
    FOR VALUES FROM ('2026-11-01') TO ('2026-12-01');

CREATE TABLE security_events_2026_12 PARTITION OF security_events
    FOR VALUES FROM ('2026-12-01') TO ('2027-01-01');

CREATE INDEX idx_events_agent_time  ON security_events(agent_id, occurred_at DESC);
CREATE INDEX idx_events_type_time   ON security_events(event_type, occurred_at DESC);
CREATE INDEX idx_events_severity    ON security_events(severity DESC, occurred_at DESC);
CREATE INDEX idx_events_fingerprint ON security_events(fingerprint);
CREATE INDEX idx_events_source_ip   ON security_events(source_ip);
CREATE INDEX idx_events_normalized  ON security_events USING GIN(normalized);

-- ============================================================
-- ALERTS
-- ============================================================

CREATE TABLE alerts (
    id                  UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    rule_id             UUID         REFERENCES detection_rules(id) ON DELETE SET NULL,
    agent_id            UUID         REFERENCES agents(id) ON DELETE SET NULL,
    event_ids           UUID[]       NOT NULL DEFAULT '{}',
    alert_type          VARCHAR(50)  NOT NULL DEFAULT 'atomic',
    title               VARCHAR(500) NOT NULL,
    description         TEXT,
    severity            INT          NOT NULL,
    threat_score        FLOAT,
    mitre_techniques    TEXT[]       NOT NULL DEFAULT '{}',
    status              VARCHAR(30)  NOT NULL DEFAULT 'new',
    assigned_to         UUID         REFERENCES users(id) ON DELETE SET NULL,
    enrichment          JSONB,
    fingerprint         TEXT         NOT NULL DEFAULT '',
    deduplicated_count  INT          NOT NULL DEFAULT 1,
    source_ip           INET,
    source_user         TEXT,
    created_at          TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at          TIMESTAMPTZ  NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_alerts_status_severity ON alerts(status, severity DESC, created_at DESC);
CREATE INDEX idx_alerts_rule            ON alerts(rule_id);
CREATE INDEX idx_alerts_agent           ON alerts(agent_id);
CREATE INDEX idx_alerts_fingerprint     ON alerts(fingerprint);
CREATE INDEX idx_alerts_threat_score    ON alerts(threat_score DESC) WHERE status = 'new';
CREATE INDEX idx_alerts_assigned        ON alerts(assigned_to) WHERE assigned_to IS NOT NULL;

-- ============================================================
-- INCIDENTS
-- ============================================================

CREATE TABLE incidents (
    id               UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    title            VARCHAR(500) NOT NULL,
    description      TEXT,
    severity         INT          NOT NULL,
    status           VARCHAR(30)  NOT NULL DEFAULT 'open',
    assigned_to      UUID         REFERENCES users(id) ON DELETE SET NULL,
    alert_ids        UUID[]       NOT NULL DEFAULT '{}',
    mitre_techniques TEXT[]       NOT NULL DEFAULT '{}',
    ai_analysis      TEXT,
    ai_analyzed_at   TIMESTAMPTZ,
    root_cause       TEXT,
    resolution_notes TEXT,
    created_at       TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at       TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    resolved_at      TIMESTAMPTZ
);

CREATE INDEX idx_incidents_status   ON incidents(status, severity DESC);
CREATE INDEX idx_incidents_assigned ON incidents(assigned_to) WHERE assigned_to IS NOT NULL;

CREATE TABLE incident_timeline (
    id          UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    incident_id UUID        NOT NULL REFERENCES incidents(id) ON DELETE CASCADE,
    actor_id    UUID,
    actor_type  VARCHAR(20) NOT NULL DEFAULT 'system',
    action      VARCHAR(255) NOT NULL,
    detail      JSONB,
    occurred_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_timeline_incident ON incident_timeline(incident_id, occurred_at ASC);

-- ============================================================
-- AUDIT LOG (append-only)
-- ============================================================

CREATE TABLE audit_log (
    id            UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    actor_id      UUID,
    actor_type    VARCHAR(30)  NOT NULL DEFAULT 'system',
    action        VARCHAR(255) NOT NULL,
    resource_type VARCHAR(100),
    resource_id   TEXT,
    metadata      JSONB,
    ip_address    INET,
    occurred_at   TIMESTAMPTZ  NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_audit_actor    ON audit_log(actor_id, occurred_at DESC);
CREATE INDEX idx_audit_resource ON audit_log(resource_type, resource_id);
CREATE INDEX idx_audit_time     ON audit_log(occurred_at DESC);

-- ============================================================
-- MITRE ATT&CK REFERENCE DATA
-- ============================================================

CREATE TABLE mitre_techniques (
    technique_id        VARCHAR(20)  PRIMARY KEY,
    name                VARCHAR(255) NOT NULL,
    tactic              VARCHAR(100),
    detectability_score INT          NOT NULL DEFAULT 50,
    description         TEXT,
    last_updated        DATE         NOT NULL DEFAULT CURRENT_DATE
);

-- Seed core techniques used by built-in detectors
INSERT INTO mitre_techniques (technique_id, name, tactic, detectability_score) VALUES
    ('T1059.001', 'PowerShell',                    'execution',            40),
    ('T1059.003', 'Windows Command Shell',          'execution',            60),
    ('T1078',     'Valid Accounts',                 'initial_access',       15),
    ('T1078.003', 'Local Accounts',                 'initial_access',       20),
    ('T1110.001', 'Brute Force: Password Guessing', 'credential_access',    80),
    ('T1110.003', 'Password Spraying',              'credential_access',    65),
    ('T1046',     'Network Service Discovery',      'discovery',            75),
    ('T1548',     'Abuse Elevation Control',        'privilege_escalation', 35),
    ('T1218',     'System Binary Proxy Execution',  'defense_evasion',      30),
    ('T1218.005', 'Mshta',                          'defense_evasion',      25),
    ('T1218.010', 'Regsvr32',                       'defense_evasion',      28),
    ('T1071',     'Application Layer Protocol',     'command_and_control',  20),
    ('T1486',     'Data Encrypted for Impact',      'impact',               55),
    ('T1530',     'Data from Cloud Storage',        'collection',           45);

-- ============================================================
-- DEFAULT ADMIN / DEMO USER (development & demo only — change password in production)
-- Password: AegisAdmin123!
-- The hash is computed at init time via pgcrypto (enabled above) so a fresh container
-- always seeds a working credential — no stale/precomputed hash to drift out of sync.
-- ============================================================

INSERT INTO users (email, password_hash, full_name, role)
VALUES (
    'admin@aegis.local',
    crypt('AegisAdmin123!', gen_salt('bf', 12)),
    'Platform Administrator',
    'admin'
);

-- ============================================================
-- DEVELOPMENT TEST AGENT
-- HMAC secret: dev-agent-hmac-secret-change-in-production
-- ============================================================

INSERT INTO agents (id, host_id, hostname, secret_hash, status)
VALUES (
    'deadbeef-dead-beef-dead-beefdeadbeef',
    'dev-agent-host-01',
    'dev-workstation',
    'dev-agent-hmac-secret-change-in-production',
    'healthy'
);

-- ============================================================
-- PHASE 3 DETECTION RULES (fixed UUIDs — used by built-in detectors)
-- ============================================================

INSERT INTO detection_rules
    (id, name, description, rule_logic, mitre_techniques, severity, category, tier, status, false_positive_rate)
VALUES
    (
        '10000000-0000-0000-0000-000000000001',
        'Brute Force Login',
        'Detects repeated authentication failures from the same source IP within a 60-second window.',
        '{"window_seconds":60,"threshold":5,"group_by":"source_ip"}'::jsonb,
        ARRAY['T1110.001'],
        70, 'credential_access', 2, 'active', 0.05
    ),
    (
        '10000000-0000-0000-0000-000000000002',
        'Suspicious PowerShell',
        'Detects PowerShell commands containing obfuscation or download cradle patterns.',
        '{"patterns":["EncodedCommand","IEX","Invoke-Expression","DownloadString","DownloadFile","ExecutionPolicy Bypass","FromBase64String","Net.WebClient"]}'::jsonb,
        ARRAY['T1059.001'],
        75, 'execution', 1, 'active', 0.10
    ),
    (
        '10000000-0000-0000-0000-000000000003',
        'Port Scan Detection',
        'Detects a single source IP probing more than 20 distinct destination ports within 60 seconds.',
        '{"window_seconds":60,"threshold":20,"group_by":"source_ip"}'::jsonb,
        ARRAY['T1046'],
        65, 'discovery', 2, 'active', 0.08
    ),
    (
        '10000000-0000-0000-0000-000000000004',
        'Privilege Escalation',
        'Detects privilege escalation events reported by the agent.',
        '{}'::jsonb,
        ARRAY['T1548'],
        80, 'privilege_escalation', 1, 'active', 0.05
    )
ON CONFLICT (id) DO NOTHING;

-- ============================================================
-- PHASE 5 — PLATFORM SETTINGS (singleton row, AI mode OFF by default)
-- id = fixed UUID '00000000-0000-0000-0000-000000000001'
-- ============================================================

CREATE TABLE platform_settings (
    id              UUID         PRIMARY KEY,
    ai_mode_enabled BOOLEAN      NOT NULL DEFAULT FALSE,
    updated_at      TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_by      TEXT
);

INSERT INTO platform_settings (id, ai_mode_enabled, updated_at)
VALUES ('00000000-0000-0000-0000-000000000001', FALSE, NOW())
ON CONFLICT DO NOTHING;
