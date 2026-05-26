# SentinelAI — Threat Scoring Design

## Purpose

The threat scoring system converts raw alert severity into a normalized, contextual threat score (0.0–1.0) that accounts for:

- How dangerous the underlying technique is
- How unusual it is for this specific environment
- How reliable the detection is (false positive history)
- How critical the affected asset is

This score is used to:
- Prioritize the analyst alert queue (high score = investigate first)
- Drive dashboard visualizations (threat heatmap, severity charts)
- Trigger escalation thresholds (score > 0.85 → page on-call analyst)

---

## Composite Score Formula

```
threat_score = clamp(
    base_severity_score
    × mitre_detectability_factor
    × prevalence_anomaly_factor
    × asset_criticality_multiplier
    × (1.0 - false_positive_penalty)
, 0.0, 1.0)
```

### Factor Definitions

#### base_severity_score
```
base_severity_score = rule.severity / 100.0
```
Range: [0.0, 1.0]. Derived from the detection rule's configured severity (0–100).

#### mitre_detectability_factor
Encodes how hard a technique is to detect correctly. Techniques that are rare, subtle, or involve legitimate tooling score higher — they represent more meaningful signal.

```
mitre_detectability_factor = 1.0 - (technique_detectability_score / 100.0)
```

Seeded values (representative):

| Technique | Description | Detectability Score | Factor |
|-----------|-------------|--------------------|----|
| T1059.001 | PowerShell | 40 | 0.60 |
| T1078 | Valid Accounts | 15 | 0.85 |
| T1110.001 | Password Guessing | 80 | 0.20 |
| T1046 | Network Service Scan | 75 | 0.25 |
| T1548 | Privilege Escalation | 35 | 0.65 |
| T1218 | LOLBin Abuse | 30 | 0.70 |
| T1071 | C2 via App Protocol | 20 | 0.80 |
| T1486 | Ransomware Encryption | 55 | 0.45 |

Values stored in `mitre_technique_metadata` reference table. Curated from MITRE ATT&CK Navigator heatmaps and D3FEND mappings.

For alerts with multiple MITRE techniques, take the **maximum** detectability factor (most dangerous technique drives the score).

#### prevalence_anomaly_factor
Measures how unusual this technique is in *this specific environment* compared to the rolling baseline. Rare techniques that suddenly appear score higher than techniques that fire constantly.

```
prevalence_anomaly_factor = clamp(
    1.0 - (technique_count_last_24h / technique_baseline_daily_avg)
, 0.1, 1.0)
```

- `technique_count_last_24h`: number of alerts for this technique in the past 24 hours in this environment
- `technique_baseline_daily_avg`: rolling 7-day average daily alert count for this technique

**Bootstrap period**: during the first 7 days, `prevalence_anomaly_factor = 1.0` (insufficient baseline data).

**Computed daily** by `PrevalenceBaselineJob`, cached in Redis:
```
scoring:baseline:{technique_id}:{env_id} → float (daily_avg)
TTL: 25 hours (refreshed daily by job)
```

#### asset_criticality_multiplier
Amplifies the score when the affected asset is critical to the business. An attack on a domain controller scores higher than the same attack on a workstation.

```
asset_criticality_multiplier = 1.0 + (asset_criticality_score / 10.0) × 0.5
```

Range: [1.0, 1.5] for criticality scores 0–10.

Default: `1.0` (if no asset record exists — conservative, not inflationary).

**Phase 1**: Asset criticality table seeded manually by admin. Future: auto-populated from CMDB integration.

#### false_positive_penalty
Reduces score for rules that historically generate false positives. Prevents noisy rules from overwhelming analysts.

```
false_positive_penalty = clamp(rule.false_positive_rate × 0.5, 0.0, 0.4)
```

- Max penalty: 0.4 (a 40% score reduction for a 80%+ FP rate rule)
- `false_positive_rate` updated incrementally when analysts mark alerts as false positive

---

## Score Bands

| Score | Label | Color | Action |
|-------|-------|-------|--------|
| 0.00–0.25 | Informational | Gray | Log only |
| 0.25–0.50 | Low | Blue | Queue for review |
| 0.50–0.70 | Medium | Amber | Analyst assignment |
| 0.70–0.85 | High | Orange | Prioritized investigation |
| 0.85–1.00 | Critical | Red | Immediate response, on-call page |

---

## Implementation

### ThreatScoringConsumer

Subscribes to `alerts.fanout` exchange, triggered for every generated alert:

```csharp
public class ThreatScoringConsumer : IConsumer<AlertGeneratedEvent>
{
    public async Task Consume(ConsumeContext<AlertGeneratedEvent> context)
    {
        var alert = context.Message;
        var score = await _scorer.ComputeAsync(
            alert.RuleId,
            alert.AgentId,
            alert.MitreTechniques,
            alert.CreatedAt);

        await _alertRepository.UpdateThreatScoreAsync(alert.AlertId, score);
        await _eventBus.PublishAsync(new ScoreComputedEvent(alert.AlertId, score));
    }
}
```

### CompositeScorer

```csharp
public class CompositeScorer
{
    public async Task<ThreatScore> ComputeAsync(
        Guid ruleId,
        Guid agentId,
        string[] mitreTechniques,
        DateTimeOffset alertTime)
    {
        var rule = await _ruleCache.GetAsync(ruleId);
        var baseSeverity = rule.Severity / 100.0;

        var detectabilityFactor = await _mitreMapper
            .GetMaxDetectabilityFactorAsync(mitreTechniques);

        var prevalenceFactor = await _prevalenceCache
            .GetAnomalyFactorAsync(mitreTechniques, alertTime);

        var criticalityMultiplier = await _assetRegistry
            .GetCriticalityMultiplierAsync(agentId);

        var fpPenalty = Math.Clamp(rule.FalsePositiveRate * 0.5, 0.0, 0.4);

        var raw = baseSeverity
            * detectabilityFactor
            * prevalenceFactor
            * criticalityMultiplier
            * (1.0 - fpPenalty);

        return new ThreatScore(
            Value: Math.Clamp(raw, 0.0, 1.0),
            Breakdown: new ScoreBreakdown(
                baseSeverity, detectabilityFactor,
                prevalenceFactor, criticalityMultiplier, fpPenalty));
    }
}
```

---

## MITRE ATT&CK Integration

### Technique Metadata Table

```sql
CREATE TABLE mitre_techniques (
    technique_id VARCHAR(20) PRIMARY KEY,     -- e.g. 'T1059.001'
    name VARCHAR(255) NOT NULL,
    tactic VARCHAR(100),                       -- e.g. 'execution'
    detectability_score INT NOT NULL,          -- 0-100
    description TEXT,
    last_updated DATE
);
```

Seeded at startup from `infra/postgres/mitre_seed.sql`. Updated periodically as ATT&CK releases new versions.

### Technique-to-Alert Mapping

Alerts carry a `mitre_techniques TEXT[]` column populated by the detection rule's `mitre_techniques` field. Incidents aggregate techniques across their linked alerts.

---

## PrevalenceBaselineJob

```
Schedule: Daily at 02:00 UTC
Duration: < 2 minutes expected

For each (technique_id, environment):
  1. Query: count of alerts with this technique in past 7 days
  2. Compute: daily_avg = total_count / 7
  3. Write: Redis SETEX scoring:baseline:{technique}:{env} 90000 {daily_avg}

Special case: if no alerts exist for a technique in 7 days → daily_avg = 0.1
(prevents division by zero and correctly scores first-occurrence as anomalous)
```

---

## Score Evolution

Threat scores are computed once at alert creation time and stored. They are not retroactively updated (audit trail integrity). However, the score breakdown is stored in `alerts.enrichment` JSONB, allowing analysts to understand why a score was assigned.

Future enhancement: score decay — reduce score if alert remains in "investigating" state for >48h without escalation (suggests analyst assessed as low priority).

---

## Testing

Each scoring factor is independently testable:

```
Unit tests:
- CompositeScorer with known inputs → expected score
- PrevalenceAnomalyFactor: baseline=0 (new technique), baseline=high (noisy rule)
- AssetCriticalityMultiplier: no asset record → 1.0 default
- FalsePositivePenalty: 0% FP rate → 0.0 penalty, 80% FP rate → 0.4 penalty

Integration tests:
- ThreatScoringConsumer: receive AlertGeneratedEvent → score persisted to DB
- PrevalenceBaselineJob: runs against seeded events → correct Redis values written
```
