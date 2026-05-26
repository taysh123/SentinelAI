# SentinelAI

AI-powered Security Operations Center platform. Modeled after CrowdStrike, Splunk, Microsoft Sentinel, and Datadog Security.

## Prerequisites

| Tool | Version | Purpose |
|------|---------|---------|
| Docker Desktop | 4.30+ | Infrastructure services |
| .NET SDK | 10.0 | Backend API |
| Node.js | 22+ | Frontend |
| npm | 10+ | Frontend packages |

## Quick Start

### 1. Configure environment

```bash
cp .env.example .env
```

Edit `.env` and set at minimum:
```
POSTGRES_PASSWORD=SentinelPg_2026!
REDIS_PASSWORD=SentinelRedis_2026!
RABBITMQ_PASSWORD=SentinelRabbit_2026!

JWT key generation (RS256):
```bash
# Generate RSA-4096 key pair
openssl genrsa -out private.pem 4096
openssl rsa -in private.pem -pubout -out public.pem
# Base64-encode for env vars
PRIVATE=$(base64 -w 0 private.pem)  # Linux
PUBLIC=$(base64 -w 0 public.pem)
```

### 2. Start infrastructure

```bash
# Starts: PostgreSQL + Redis + RabbitMQ
docker compose up -d
```

Wait for services to be healthy:
```bash
docker compose ps
```

**Infrastructure URLs:**
| Service | URL |
|---------|-----|
| PostgreSQL | `localhost:5432` |
| Redis | `localhost:6379` |
| RabbitMQ Management | http://localhost:15672 (guest/guest in dev) |

### 3. Start the API

```bash
cd src
dotnet run --project SentinelAI.Api
```

API runs at `http://localhost:5000`

Health check: http://localhost:5000/health

OpenAPI (dev only): http://localhost:5000/openapi/v1.json

### 4. Start the frontend

```bash
cd frontend
npm install        # first time only
npm run dev
```

Frontend: http://localhost:3000

---

## Development

### Running tests

```bash
cd src
dotnet test SentinelAI.slnx
```

### Linting

```bash
# Backend
cd src && dotnet build SentinelAI.slnx -warnaserror

# Frontend
cd frontend && npm run lint && npm run type-check
```

### Docker full stack (Phase 1B+)

Once Docker images exist, start everything:
```bash
docker compose --profile app up --build
```

---

## Project Structure

```
SentinelAI/
├── src/
│   ├── SentinelAI.Api/            # ASP.NET Core 10 host
│   ├── SentinelAI.SharedKernel/   # Cross-cutting interfaces
│   ├── SentinelAI.Tests/          # xUnit test project
│   └── SentinelAI.Modules/
│       ├── Auth/                  # Authentication bounded context
│       ├── Agents/                # Agent management
│       ├── Ingestion/             # Event ingestion pipeline
│       ├── Detection/             # Detection engine
│       ├── Alerts/                # Alert streaming
│       ├── Incidents/             # Incident management
│       ├── ThreatScoring/         # Composite threat scoring
│       └── AiAnalysis/            # AI-powered analysis
├── frontend/                      # Next.js 15 App Router
├── infra/
│   ├── docker/                    # Dockerfiles
│   ├── postgres/                  # Schema migrations
│   ├── rabbitmq/                  # Topology reference
│   └── redis/                     # Redis config
└── docs/                          # Architecture documentation
```

---

## Architecture

See `docs/architecture.md` for the full system design including:
- Bounded context map
- Event flow diagrams
- Detection engine design
- Security architecture (JWT, RBAC, agent auth)
- Real-time streaming (SignalR + Redis backplane)

---

## Environment Variables

See `.env.example` for all required variables.

**Never commit secrets.** All sensitive values are loaded from environment variables at runtime. The `appsettings.json` contains only non-sensitive defaults and structure.
