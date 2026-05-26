# SentinelAI — Deployment Strategy

## Local Development

All infrastructure services run in Docker. Application code runs natively for fast iteration.

### Docker Compose Services

```yaml
# docker-compose.yml (infrastructure only)
services:
  postgres:
    image: postgres:16-alpine
    environment:
      POSTGRES_DB: sentinelai
      POSTGRES_USER: sentinel
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
    ports: ["5432:5432"]
    volumes:
      - postgres-data:/var/lib/postgresql/data
      - ./infra/postgres/init.sql:/docker-entrypoint-initdb.d/01-schema.sql
      - ./infra/postgres/seed.sql:/docker-entrypoint-initdb.d/02-seed.sql
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U sentinel -d sentinelai"]
      interval: 10s
      retries: 5

  redis:
    image: redis:7-alpine
    command: redis-server --requirepass ${REDIS_PASSWORD} --loglevel warning
    ports: ["6379:6379"]
    volumes: ["redis-data:/data"]
    healthcheck:
      test: ["CMD", "redis-cli", "--pass", "${REDIS_PASSWORD}", "ping"]
      interval: 10s

  rabbitmq:
    image: rabbitmq:3.13-management-alpine
    environment:
      RABBITMQ_DEFAULT_USER: sentinel
      RABBITMQ_DEFAULT_PASS: ${RABBITMQ_PASSWORD}
      RABBITMQ_LOAD_DEFINITIONS: /etc/rabbitmq/definitions.json
    ports:
      - "5672:5672"
      - "15672:15672"   # Management UI (dev only)
    volumes:
      - ./infra/rabbitmq/definitions.json:/etc/rabbitmq/definitions.json
    healthcheck:
      test: ["CMD", "rabbitmq-diagnostics", "-q", "ping"]
      interval: 15s

volumes:
  postgres-data:
  redis-data:
```

### docker-compose.override.yml (local dev additions)

```yaml
# docker-compose.override.yml — local dev only, not committed
services:
  api:
    build:
      context: .
      dockerfile: infra/docker/api.Dockerfile
    environment:
      ASPNETCORE_ENVIRONMENT: Development
      ConnectionStrings__Postgres: Host=postgres;Database=sentinelai;Username=sentinel;Password=${POSTGRES_PASSWORD}
      ConnectionStrings__Redis: localhost:6379,password=${REDIS_PASSWORD}
      ConnectionStrings__RabbitMQ: amqp://sentinel:${RABBITMQ_PASSWORD}@rabbitmq:5672
    depends_on:
      postgres: { condition: service_healthy }
      redis: { condition: service_healthy }
      rabbitmq: { condition: service_healthy }
    ports: ["5000:8080"]

  frontend:
    build:
      context: ./frontend
      dockerfile: ../infra/docker/frontend.Dockerfile
    environment:
      NEXT_PUBLIC_API_URL: http://localhost:5000
    ports: ["3000:3000"]
    depends_on: [api]
```

---

## Required Environment Variables

`.env.example` (committed — template only, no real values):

```bash
# Database
POSTGRES_PASSWORD=changeme

# Redis
REDIS_PASSWORD=changeme

# RabbitMQ
RABBITMQ_PASSWORD=changeme

# JWT (RS256 key pair — generate with: openssl genrsa -out private.pem 2048)
JWT_PRIVATE_KEY_BASE64=base64_encoded_pem_here
JWT_PUBLIC_KEY_BASE64=base64_encoded_pem_here

# Claude API (for AI incident analysis)
CLAUDE_API_KEY=sk-ant-...

# App settings
ASPNETCORE_ENVIRONMENT=Development
API_BASE_URL=http://localhost:5000
```

**Never commit `.env`** — only `.env.example` is tracked.

---

## Dockerfile Designs

### API Dockerfile

```dockerfile
# infra/docker/api.Dockerfile
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY src/ .
RUN dotnet restore SentinelAI.sln
RUN dotnet publish SentinelAI.Api/SentinelAI.Api.csproj \
    -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
# Non-root user for security
RUN groupadd --gid 1001 sentinelai && \
    useradd --uid 1001 --gid 1001 --no-create-home sentinelai
WORKDIR /app
COPY --from=build /app/publish .
USER sentinelai
EXPOSE 8080
ENTRYPOINT ["dotnet", "SentinelAI.Api.dll"]
```

### Frontend Dockerfile

```dockerfile
# infra/docker/frontend.Dockerfile
FROM node:20-alpine AS deps
WORKDIR /app
COPY package*.json .
RUN npm ci --only=production

FROM node:20-alpine AS build
WORKDIR /app
COPY --from=deps /app/node_modules ./node_modules
COPY . .
RUN npm run build

FROM node:20-alpine AS runtime
RUN addgroup --gid 1001 nodejs && adduser --uid 1001 --gid 1001 --disabled-password nextjs
WORKDIR /app
COPY --from=build /app/.next/standalone ./
COPY --from=build /app/.next/static ./.next/static
USER nextjs
EXPOSE 3000
CMD ["node", "server.js"]
```

---

## Database Migrations

**Strategy**: SQL migration files in `infra/postgres/migrations/`, numbered sequentially.

```
infra/postgres/
├── init.sql               # Applied once on container init (schema bootstrap)
├── seed.sql               # Reference data (MITRE techniques, default rules)
└── migrations/
    ├── 001_initial_schema.sql
    ├── 002_add_indexes.sql
    ├── 003_agents_table.sql
    └── ...
```

**Tool**: Either EF Core migrations (Code-First) OR manual SQL files tracked in `_schema_migrations` table. Decision to be made in Phase 1.

**Partition creation**: Monthly `security_events` partitions created by a scheduled PostgreSQL job or manually added to the migrations sequence before the month starts.

---

## Health Endpoints

```
GET /health          → 200 OK (liveness — is the process alive?)
GET /health/ready    → 200 OK (readiness — can it serve traffic?)
                     → 503 (DB/Redis/RabbitMQ not reachable)
```

Docker healthchecks and Kubernetes readiness probes point to `/health/ready`.

---

## Future: Kubernetes

The Docker Compose design anticipates Kubernetes extraction:

| Service | K8s Resource | Notes |
|---------|-------------|-------|
| API | Deployment (3 replicas) | Stateless, scales horizontally |
| Frontend | Deployment (2 replicas) | Next.js standalone mode |
| PostgreSQL | StatefulSet | Separate PVC per pod |
| Redis | StatefulSet or Redis Operator | Redis Sentinel for HA |
| RabbitMQ | StatefulSet or RabbitMQ Operator | Mirrored queues |

Bounded contexts can be extracted to independent Deployments by splitting the `.sln` and adjusting service registration.
