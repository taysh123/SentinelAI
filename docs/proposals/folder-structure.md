# SentinelAI — Proposed Folder Structure

## Full Directory Tree

```
SentinelAI/
│
├── CLAUDE.md                               # AI guidance for this project
├── .gitignore
├── .env.example                            # Required env vars (no values)
├── docker-compose.yml                      # Infrastructure services
│
├── docs/
│   ├── architecture.md
│   ├── bounded-contexts.md
│   ├── security-architecture.md
│   ├── detection-engine-design.md
│   ├── threat-scoring-design.md
│   ├── realtime-architecture.md
│   ├── development-workflow.md
│   ├── roadmap.md
│   ├── testing-strategy.md
│   ├── git-workflow.md
│   ├── deployment-strategy.md
│   ├── token-efficiency-rules.md
│   └── proposals/
│       ├── folder-structure.md             # (this file)
│       ├── database-schema.md
│       ├── api-structure.md
│       ├── event-lifecycle.md
│       └── module-ownership.md
│
├── src/
│   │
│   ├── SentinelAI.sln
│   │
│   ├── SentinelAI.Api/                     # Entry point — thin, no business logic
│   │   ├── SentinelAI.Api.csproj
│   │   ├── Program.cs
│   │   ├── appsettings.json
│   │   ├── appsettings.Development.json
│   │   ├── Controllers/
│   │   │   ├── AuthController.cs
│   │   │   ├── AgentsController.cs
│   │   │   ├── EventsController.cs
│   │   │   ├── AlertsController.cs
│   │   │   ├── IncidentsController.cs
│   │   │   ├── DetectionRulesController.cs
│   │   │   └── AuditController.cs
│   │   ├── Hubs/
│   │   │   ├── AlertHub.cs
│   │   │   └── AgentCommandHub.cs
│   │   └── Middleware/
│   │       ├── ErrorHandlingMiddleware.cs
│   │       ├── RequestLoggingMiddleware.cs
│   │       ├── SecurityHeadersMiddleware.cs
│   │       ├── RateLimitingMiddleware.cs    # configured via builder
│   │       └── CorrelationIdMiddleware.cs
│   │
│   ├── SentinelAI.Modules/
│   │   │
│   │   ├── Auth/
│   │   │   ├── Auth.Application/
│   │   │   │   ├── Auth.Application.csproj
│   │   │   │   ├── Commands/
│   │   │   │   │   ├── LoginCommand.cs
│   │   │   │   │   ├── LoginCommandHandler.cs
│   │   │   │   │   ├── RefreshTokenCommand.cs
│   │   │   │   │   └── LogoutCommand.cs
│   │   │   │   ├── Queries/
│   │   │   │   │   └── GetCurrentUserQuery.cs
│   │   │   │   ├── Services/
│   │   │   │   │   └── ITokenService.cs
│   │   │   │   └── DTOs/
│   │   │   │       ├── LoginRequest.cs
│   │   │   │       ├── LoginResponse.cs
│   │   │   │       └── UserDto.cs
│   │   │   ├── Auth.Domain/
│   │   │   │   ├── Auth.Domain.csproj
│   │   │   │   ├── Entities/
│   │   │   │   │   ├── User.cs
│   │   │   │   │   └── RefreshToken.cs
│   │   │   │   ├── Events/
│   │   │   │   │   ├── UserLoggedInEvent.cs
│   │   │   │   │   └── TokenRevokedEvent.cs
│   │   │   │   └── Enums/
│   │   │   │       └── Role.cs
│   │   │   └── Auth.Infrastructure/
│   │   │       ├── Auth.Infrastructure.csproj
│   │   │       ├── Repositories/
│   │   │       │   ├── UserRepository.cs
│   │   │       │   └── RefreshTokenRepository.cs
│   │   │       ├── Services/
│   │   │       │   └── JwtTokenService.cs
│   │   │       ├── Persistence/
│   │   │       │   └── AuthDbContext.cs
│   │   │       └── ServiceExtensions.cs    # AddAuthModule(services)
│   │   │
│   │   ├── Agents/
│   │   │   ├── Agents.Application/
│   │   │   │   ├── Commands/
│   │   │   │   │   ├── RegisterAgentCommand.cs
│   │   │   │   │   └── ProcessHeartbeatCommand.cs
│   │   │   │   ├── Queries/
│   │   │   │   │   ├── GetAgentQuery.cs
│   │   │   │   │   └── ListAgentsQuery.cs
│   │   │   │   ├── Jobs/
│   │   │   │   │   └── AgentOfflineDetectionJob.cs
│   │   │   │   └── DTOs/
│   │   │   │       ├── AgentDto.cs
│   │   │   │       ├── RegisterAgentRequest.cs
│   │   │   │       └── HeartbeatRequest.cs
│   │   │   ├── Agents.Domain/
│   │   │   │   ├── Entities/
│   │   │   │   │   └── Agent.cs
│   │   │   │   ├── Events/
│   │   │   │   │   ├── AgentRegisteredEvent.cs
│   │   │   │   │   ├── HeartbeatReceivedEvent.cs
│   │   │   │   │   └── AgentOfflineEvent.cs
│   │   │   │   └── Enums/
│   │   │   │       └── AgentStatus.cs
│   │   │   └── Agents.Infrastructure/
│   │   │       ├── Repositories/
│   │   │       │   └── AgentRepository.cs
│   │   │       ├── Persistence/
│   │   │       │   └── AgentsDbContext.cs
│   │   │       └── ServiceExtensions.cs
│   │   │
│   │   ├── Ingestion/
│   │   │   ├── Ingestion.Application/
│   │   │   │   ├── Consumers/
│   │   │   │   │   └── NormalizationConsumer.cs
│   │   │   │   ├── Pipelines/
│   │   │   │   │   ├── EventNormalizationPipeline.cs
│   │   │   │   │   ├── EventEnrichmentStep.cs
│   │   │   │   │   └── FingerprintComputationStep.cs
│   │   │   │   ├── Services/
│   │   │   │   │   └── EventBatchProcessor.cs
│   │   │   │   └── DTOs/
│   │   │   │       ├── RawEventDto.cs
│   │   │   │       └── EventBatchResponse.cs
│   │   │   ├── Ingestion.Domain/
│   │   │   │   ├── Entities/
│   │   │   │   │   ├── RawEvent.cs
│   │   │   │   │   └── NormalizedEvent.cs
│   │   │   │   ├── Events/
│   │   │   │   │   ├── EventReceivedEvent.cs
│   │   │   │   │   └── EventNormalizedEvent.cs
│   │   │   │   └── ValueObjects/
│   │   │   │       └── EventFingerprint.cs
│   │   │   └── Ingestion.Infrastructure/
│   │   │       ├── Publishers/
│   │   │       │   └── EventPublisher.cs
│   │   │       ├── Repositories/
│   │   │       │   └── SecurityEventRepository.cs
│   │   │       ├── Persistence/
│   │   │       │   └── IngestionDbContext.cs
│   │   │       └── ServiceExtensions.cs
│   │   │
│   │   ├── Detection/
│   │   │   ├── Detection.Application/
│   │   │   │   ├── Engine/
│   │   │   │   │   ├── DetectionOrchestrator.cs
│   │   │   │   │   └── DetectionContext.cs
│   │   │   │   ├── Rules/
│   │   │   │   │   ├── RuleCache.cs          # Redis-backed rule cache
│   │   │   │   │   └── RuleConditionEvaluator.cs
│   │   │   │   ├── Consumers/
│   │   │   │   │   ├── Tier1EventConsumer.cs
│   │   │   │   │   └── Tier2EventConsumer.cs
│   │   │   │   ├── Jobs/
│   │   │   │   │   └── Tier3BatchDetectionJob.cs
│   │   │   │   └── DTOs/
│   │   │   │       ├── DetectionRuleDto.cs
│   │   │   │       └── RuleTestResult.cs
│   │   │   ├── Detection.Domain/
│   │   │   │   ├── Entities/
│   │   │   │   │   ├── DetectionRule.cs
│   │   │   │   │   └── EvaluationContext.cs
│   │   │   │   ├── Events/
│   │   │   │   │   ├── AlertGeneratedEvent.cs
│   │   │   │   │   └── RuleTriggeredEvent.cs
│   │   │   │   ├── Detectors/
│   │   │   │   │   ├── IDetector.cs
│   │   │   │   │   ├── DetectionResult.cs
│   │   │   │   │   ├── BruteForceDetector.cs
│   │   │   │   │   ├── SuspiciousPowerShellDetector.cs
│   │   │   │   │   ├── PortScanDetector.cs
│   │   │   │   │   ├── ImpossibleTravelDetector.cs
│   │   │   │   │   ├── PrivilegeEscalationDetector.cs
│   │   │   │   │   ├── SuspiciousProcessDetector.cs
│   │   │   │   │   ├── BurstAnomalyDetector.cs
│   │   │   │   │   └── MaliciousIpDetector.cs
│   │   │   │   └── Enums/
│   │   │   │       └── DetectionTier.cs
│   │   │   └── Detection.Infrastructure/
│   │   │       ├── State/
│   │   │       │   └── RedisWindowState.cs   # Sliding window implementation
│   │   │       ├── Repositories/
│   │   │       │   └── DetectionRuleRepository.cs
│   │   │       ├── Persistence/
│   │   │       │   └── DetectionDbContext.cs
│   │   │       └── ServiceExtensions.cs
│   │   │
│   │   ├── Alerts/
│   │   │   ├── Alerts.Application/
│   │   │   │   ├── Consumers/
│   │   │   │   │   ├── AlertPersistConsumer.cs
│   │   │   │   │   └── AlertStreamConsumer.cs
│   │   │   │   ├── Deduplication/
│   │   │   │   │   └── AlertDeduplicator.cs  # Redis fingerprint cache
│   │   │   │   ├── Commands/
│   │   │   │   │   ├── UpdateAlertStatusCommand.cs
│   │   │   │   │   └── AssignAlertCommand.cs
│   │   │   │   ├── Queries/
│   │   │   │   │   ├── GetAlertQuery.cs
│   │   │   │   │   └── ListAlertsQuery.cs
│   │   │   │   └── DTOs/
│   │   │   │       └── AlertDto.cs
│   │   │   ├── Alerts.Domain/
│   │   │   │   ├── Entities/
│   │   │   │   │   ├── Alert.cs
│   │   │   │   │   └── AlertGroup.cs
│   │   │   │   ├── Events/
│   │   │   │   │   ├── AlertDispatchedEvent.cs
│   │   │   │   │   └── AlertAcknowledgedEvent.cs
│   │   │   │   └── Enums/
│   │   │   │       └── AlertStatus.cs
│   │   │   └── Alerts.Infrastructure/
│   │   │       ├── Repositories/
│   │   │       │   └── AlertRepository.cs
│   │   │       ├── Persistence/
│   │   │       │   └── AlertsDbContext.cs
│   │   │       ├── SignalR/
│   │   │       │   └── AlertHubDispatcher.cs # Wraps IHubContext<AlertHub>
│   │   │       └── ServiceExtensions.cs
│   │   │
│   │   ├── Incidents/
│   │   │   ├── Incidents.Application/
│   │   │   │   ├── Commands/
│   │   │   │   │   ├── CreateIncidentCommand.cs
│   │   │   │   │   ├── UpdateIncidentStatusCommand.cs
│   │   │   │   │   └── TriggerAiAnalysisCommand.cs
│   │   │   │   ├── Queries/
│   │   │   │   │   ├── GetIncidentQuery.cs
│   │   │   │   │   └── ListIncidentsQuery.cs
│   │   │   │   └── DTOs/
│   │   │   │       ├── IncidentDto.cs
│   │   │   │       └── IncidentTimelineEntryDto.cs
│   │   │   ├── Incidents.Domain/
│   │   │   │   ├── Entities/
│   │   │   │   │   ├── Incident.cs
│   │   │   │   │   └── IncidentTimeline.cs
│   │   │   │   ├── Events/
│   │   │   │   │   ├── IncidentCreatedEvent.cs
│   │   │   │   │   ├── IncidentEscalatedEvent.cs
│   │   │   │   │   └── IncidentResolvedEvent.cs
│   │   │   │   └── Enums/
│   │   │   │       └── IncidentStatus.cs
│   │   │   └── Incidents.Infrastructure/
│   │   │       ├── Repositories/
│   │   │       │   └── IncidentRepository.cs
│   │   │       ├── Persistence/
│   │   │       │   └── IncidentsDbContext.cs
│   │   │       └── ServiceExtensions.cs
│   │   │
│   │   ├── ThreatScoring/
│   │   │   ├── ThreatScoring.Application/
│   │   │   │   ├── Consumers/
│   │   │   │   │   └── ThreatScoringConsumer.cs
│   │   │   │   ├── Scoring/
│   │   │   │   │   ├── CompositeScorer.cs
│   │   │   │   │   ├── MitreMapper.cs
│   │   │   │   │   └── PrevalenceCache.cs     # Redis-backed baselines
│   │   │   │   └── Jobs/
│   │   │   │       └── PrevalenceBaselineJob.cs
│   │   │   ├── ThreatScoring.Domain/
│   │   │   │   ├── Entities/
│   │   │   │   │   └── ThreatScore.cs
│   │   │   │   ├── ValueObjects/
│   │   │   │   │   └── ScoreBreakdown.cs
│   │   │   │   └── Events/
│   │   │   │       └── ScoreComputedEvent.cs
│   │   │   └── ThreatScoring.Infrastructure/
│   │   │       ├── Repositories/
│   │   │       │   └── MitreTechniqueRepository.cs
│   │   │       ├── Persistence/
│   │   │       │   └── ThreatScoringDbContext.cs
│   │   │       └── ServiceExtensions.cs
│   │   │
│   │   └── AiAnalysis/
│   │       ├── AiAnalysis.Application/
│   │       │   ├── Services/
│   │       │   │   └── IncidentAnalysisService.cs
│   │       │   ├── Prompts/
│   │       │   │   ├── SystemPrompt.cs
│   │       │   │   └── AnalysisPromptBuilder.cs
│   │       │   └── DTOs/
│   │       │       └── AnalysisRequest.cs
│   │       ├── AiAnalysis.Domain/
│   │       │   └── Events/
│   │       │       └── AnalysisCompletedEvent.cs
│   │       └── AiAnalysis.Infrastructure/
│   │           ├── Clients/
│   │           │   └── ClaudeApiClient.cs      # Anthropic SDK wrapper
│   │           └── ServiceExtensions.cs
│   │
│   ├── SentinelAI.SharedKernel/
│   │   ├── SentinelAI.SharedKernel.csproj
│   │   ├── Events/
│   │   │   ├── IDomainEvent.cs
│   │   │   └── IIntegrationEvent.cs
│   │   ├── Messaging/
│   │   │   ├── IEventBus.cs
│   │   │   └── IRabbitMQPublisher.cs
│   │   ├── Security/
│   │   │   ├── PolicyNames.cs
│   │   │   └── ClaimsExtensions.cs
│   │   ├── Persistence/
│   │   │   ├── IRepository.cs
│   │   │   └── IUnitOfWork.cs
│   │   ├── Observability/
│   │   │   └── LoggerExtensions.cs
│   │   └── Audit/
│   │       ├── IAuditLog.cs
│   │       └── AuditEntry.cs
│   │
│   └── SentinelAI.Tests/
│       ├── SentinelAI.Tests.csproj
│       ├── Unit/
│       │   ├── Detection/
│       │   │   ├── BruteForceDetectorTests.cs
│       │   │   ├── SuspiciousPowerShellDetectorTests.cs
│       │   │   ├── PortScanDetectorTests.cs
│       │   │   └── CompositeScorerTests.cs
│       │   └── Auth/
│       │       └── JwtTokenServiceTests.cs
│       ├── Integration/
│       │   ├── Ingestion/
│       │   │   ├── EventBatchIngestionTests.cs
│       │   │   └── NormalizationPipelineTests.cs
│       │   ├── Detection/
│       │   │   └── DetectionPipelineTests.cs
│       │   └── Auth/
│       │       └── AuthFlowTests.cs
│       ├── Architecture/
│       │   └── DependencyDirectionTests.cs
│       ├── E2E/
│       │   └── AlertFlowE2ETests.cs
│       └── Load/
│           └── IngestionLoadTest.cs
│
├── frontend/
│   ├── package.json
│   ├── package-lock.json
│   ├── next.config.ts
│   ├── tailwind.config.ts
│   ├── tsconfig.json
│   ├── components.json                         # shadcn/ui config
│   └── src/
│       ├── app/
│       │   ├── layout.tsx
│       │   ├── (auth)/
│       │   │   ├── login/
│       │   │   │   └── page.tsx
│       │   │   └── layout.tsx
│       │   └── (dashboard)/
│       │       ├── layout.tsx
│       │       ├── dashboard/
│       │       │   └── page.tsx
│       │       ├── alerts/
│       │       │   ├── page.tsx
│       │       │   └── [id]/page.tsx
│       │       ├── incidents/
│       │       │   ├── page.tsx
│       │       │   └── [id]/page.tsx
│       │       ├── agents/
│       │       │   ├── page.tsx
│       │       │   └── [id]/page.tsx
│       │       ├── logs/
│       │       │   └── page.tsx
│       │       ├── rules/
│       │       │   └── page.tsx
│       │       └── audit/
│       │           └── page.tsx
│       ├── components/
│       │   ├── ui/                             # shadcn/ui primitives
│       │   ├── layout/
│       │   │   ├── Sidebar.tsx
│       │   │   ├── TopNav.tsx
│       │   │   └── StatusBar.tsx               # connection status, clock
│       │   ├── alerts/
│       │   │   ├── AlertFeed.tsx               # realtime list
│       │   │   ├── AlertCard.tsx
│       │   │   ├── SeverityBadge.tsx
│       │   │   └── AlertDetailDrawer.tsx
│       │   ├── dashboard/
│       │   │   ├── LiveEventTicker.tsx
│       │   │   ├── ThreatHeatmap.tsx
│       │   │   ├── MetricsSummaryBar.tsx
│       │   │   └── RecentAlertsTable.tsx
│       │   ├── incidents/
│       │   │   ├── IncidentBoard.tsx
│       │   │   ├── IncidentCard.tsx
│       │   │   ├── IncidentTimeline.tsx
│       │   │   └── AiAnalysisPanel.tsx
│       │   ├── charts/
│       │   │   ├── SeverityDistributionChart.tsx
│       │   │   ├── ThreatTrendChart.tsx
│       │   │   └── AgentEventVolumeChart.tsx
│       │   └── agents/
│       │       ├── AgentHealthGrid.tsx
│       │       └── AgentStatusBadge.tsx
│       ├── lib/
│       │   ├── api/
│       │   │   ├── client.ts               # base fetch wrapper with auth headers
│       │   │   ├── alerts.ts
│       │   │   ├── incidents.ts
│       │   │   ├── agents.ts
│       │   │   └── auth.ts
│       │   ├── signalr/
│       │   │   └── alertConnection.ts
│       │   ├── stores/
│       │   │   ├── alertStore.ts           # Zustand
│       │   │   ├── incidentStore.ts
│       │   │   └── authStore.ts
│       │   └── utils/
│       │       ├── formatters.ts
│       │       └── severity.ts
│       ├── hooks/
│       │   ├── useAlertStream.ts
│       │   ├── useIncidents.ts
│       │   ├── useAgents.ts
│       │   └── useAuth.ts
│       └── types/
│           ├── alert.ts
│           ├── incident.ts
│           ├── agent.ts
│           └── auth.ts
│
└── infra/
    ├── docker/
    │   ├── api.Dockerfile
    │   └── frontend.Dockerfile
    ├── postgres/
    │   ├── init.sql                        # Full schema bootstrap
    │   ├── seed.sql                        # MITRE techniques, default rules
    │   └── migrations/
    │       └── 001_initial_schema.sql
    ├── rabbitmq/
    │   └── definitions.json                # Exchange, queue, binding topology
    └── redis/
        └── redis.conf                      # maxmemory, eviction policy
```
