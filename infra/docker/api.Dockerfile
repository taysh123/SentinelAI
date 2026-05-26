# ── Build stage ───────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore dependencies first (layer cache optimization)
COPY src/SentinelAI.slnx ./
COPY src/SentinelAI.Api/SentinelAI.Api.csproj                         SentinelAI.Api/
COPY src/SentinelAI.SharedKernel/SentinelAI.SharedKernel.csproj       SentinelAI.SharedKernel/
COPY src/SentinelAI.Tests/SentinelAI.Tests.csproj                     SentinelAI.Tests/

# Copy module projects
COPY src/SentinelAI.Modules/Auth/Auth.Domain/Auth.Domain.csproj                             SentinelAI.Modules/Auth/Auth.Domain/
COPY src/SentinelAI.Modules/Auth/Auth.Application/Auth.Application.csproj                   SentinelAI.Modules/Auth/Auth.Application/
COPY src/SentinelAI.Modules/Auth/Auth.Infrastructure/Auth.Infrastructure.csproj             SentinelAI.Modules/Auth/Auth.Infrastructure/
COPY src/SentinelAI.Modules/Agents/Agents.Domain/Agents.Domain.csproj                       SentinelAI.Modules/Agents/Agents.Domain/
COPY src/SentinelAI.Modules/Agents/Agents.Application/Agents.Application.csproj             SentinelAI.Modules/Agents/Agents.Application/
COPY src/SentinelAI.Modules/Agents/Agents.Infrastructure/Agents.Infrastructure.csproj       SentinelAI.Modules/Agents/Agents.Infrastructure/
COPY src/SentinelAI.Modules/Ingestion/Ingestion.Domain/Ingestion.Domain.csproj             SentinelAI.Modules/Ingestion/Ingestion.Domain/
COPY src/SentinelAI.Modules/Ingestion/Ingestion.Application/Ingestion.Application.csproj   SentinelAI.Modules/Ingestion/Ingestion.Application/
COPY src/SentinelAI.Modules/Ingestion/Ingestion.Infrastructure/Ingestion.Infrastructure.csproj SentinelAI.Modules/Ingestion/Ingestion.Infrastructure/
COPY src/SentinelAI.Modules/Detection/Detection.Domain/Detection.Domain.csproj             SentinelAI.Modules/Detection/Detection.Domain/
COPY src/SentinelAI.Modules/Detection/Detection.Application/Detection.Application.csproj   SentinelAI.Modules/Detection/Detection.Application/
COPY src/SentinelAI.Modules/Detection/Detection.Infrastructure/Detection.Infrastructure.csproj SentinelAI.Modules/Detection/Detection.Infrastructure/
COPY src/SentinelAI.Modules/Alerts/Alerts.Domain/Alerts.Domain.csproj                       SentinelAI.Modules/Alerts/Alerts.Domain/
COPY src/SentinelAI.Modules/Alerts/Alerts.Application/Alerts.Application.csproj             SentinelAI.Modules/Alerts/Alerts.Application/
COPY src/SentinelAI.Modules/Alerts/Alerts.Infrastructure/Alerts.Infrastructure.csproj       SentinelAI.Modules/Alerts/Alerts.Infrastructure/
COPY src/SentinelAI.Modules/Incidents/Incidents.Domain/Incidents.Domain.csproj             SentinelAI.Modules/Incidents/Incidents.Domain/
COPY src/SentinelAI.Modules/Incidents/Incidents.Application/Incidents.Application.csproj   SentinelAI.Modules/Incidents/Incidents.Application/
COPY src/SentinelAI.Modules/Incidents/Incidents.Infrastructure/Incidents.Infrastructure.csproj SentinelAI.Modules/Incidents/Incidents.Infrastructure/
COPY src/SentinelAI.Modules/ThreatScoring/ThreatScoring.Domain/ThreatScoring.Domain.csproj             SentinelAI.Modules/ThreatScoring/ThreatScoring.Domain/
COPY src/SentinelAI.Modules/ThreatScoring/ThreatScoring.Application/ThreatScoring.Application.csproj   SentinelAI.Modules/ThreatScoring/ThreatScoring.Application/
COPY src/SentinelAI.Modules/ThreatScoring/ThreatScoring.Infrastructure/ThreatScoring.Infrastructure.csproj SentinelAI.Modules/ThreatScoring/ThreatScoring.Infrastructure/
COPY src/SentinelAI.Modules/AiAnalysis/AiAnalysis.Domain/AiAnalysis.Domain.csproj             SentinelAI.Modules/AiAnalysis/AiAnalysis.Domain/
COPY src/SentinelAI.Modules/AiAnalysis/AiAnalysis.Application/AiAnalysis.Application.csproj   SentinelAI.Modules/AiAnalysis/AiAnalysis.Application/
COPY src/SentinelAI.Modules/AiAnalysis/AiAnalysis.Infrastructure/AiAnalysis.Infrastructure.csproj SentinelAI.Modules/AiAnalysis/AiAnalysis.Infrastructure/

RUN dotnet restore SentinelAI.slnx

# Copy all source and publish
COPY src/ .
RUN dotnet publish SentinelAI.Api/SentinelAI.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    --self-contained false

# ── Runtime stage ─────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

# Non-root user
RUN groupadd --gid 1001 sentinelai && \
    useradd --uid 1001 --gid 1001 --no-create-home --shell /bin/false sentinelai

WORKDIR /app
COPY --from=build /app/publish .
RUN chown -R sentinelai:sentinelai /app

USER sentinelai
EXPOSE 8080

ENTRYPOINT ["dotnet", "SentinelAI.Api.dll"]
