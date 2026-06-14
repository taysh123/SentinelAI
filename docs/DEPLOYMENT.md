# SentinelAI — Deployment Plan (Vercel frontend + backend hosting)

> **Status: planning only.** This document describes *how* to deploy. No infrastructure has been
> provisioned and no deploy has been run. Apply it when ready.

SentinelAI is split into two independently deployable units:

- **Frontend** — Next.js 15 app (`frontend/`) → **Vercel**.
- **Backend** — ASP.NET Core API + PostgreSQL + Redis + RabbitMQ → a **container host** with
  managed data services.

```
[ Browser ] → [ Vercel: Next.js ] → (HTTPS REST + WSS SignalR) → [ Backend host: .NET API ]
                                                                     ├─ PostgreSQL (managed)
                                                                     ├─ Redis (managed)
                                                                     └─ RabbitMQ (managed)
```

---

## 1. Frontend → Vercel

The app already builds in standalone mode and proxies `/api` + `/hubs` (`frontend/next.config.ts`).

**Project setup**
- Import the GitHub repo into Vercel; set **Root Directory = `frontend`** (Vercel auto-detects Next.js).
- Build command `next build` and output are auto-detected; no `vercel.json` is strictly required.

**Environment variables** (Vercel → Project → Settings → Environment Variables):
| Variable | Value | Notes |
|---|---|---|
| `NEXT_PUBLIC_API_URL` | `https://api.your-domain.com` | Public backend base URL. Baked at build — redeploy on change. |
| `NEXT_PUBLIC_GOOGLE_CLIENT_ID` | `<id>.apps.googleusercontent.com` | Optional; omit to hide the Google button. |

**Optional `vercel.json`** (only if you want to pin settings — not created yet):
```json
{
  "buildCommand": "next build",
  "framework": "nextjs"
}
```

**Note on SignalR:** `NEXT_PUBLIC_API_URL` must be the externally reachable backend URL so the
browser opens the WebSocket to `wss://api.your-domain.com/hubs/*` directly (Vercel does not proxy
long-lived WebSockets via rewrites). Ensure the backend host allows WSS and the Vercel origin in CORS.

---

## 2. Backend → container host + managed data

The API ships as a container (`infra/docker/api.Dockerfile`). Recommended hosts (any works):

| Host | Why | Managed data |
|---|---|---|
| **Railway** (recommended) | One project can run the API container **and** Postgres/Redis/RabbitMQ plugins; simplest end-to-end. | Built-in Postgres, Redis; RabbitMQ via template |
| **Render** | Simple container + managed Postgres/Redis; add CloudAMQP for RabbitMQ. | Render Postgres/Redis + CloudAMQP |
| **Fly.io** | Global, cheap, good WebSocket support. | Fly Postgres + Upstash Redis + CloudAMQP |
| **Azure Container Apps** | Enterprise; pairs with Azure DB for PostgreSQL, Azure Cache for Redis. | Azure managed services |

**Managed data service options:** PostgreSQL → Neon / Supabase / host-native · Redis → Upstash /
host-native · RabbitMQ → CloudAMQP / host template.

**Backend environment variables** (map to the existing config keys):
| Variable | Example |
|---|---|
| `ConnectionStrings__Postgres` | `Host=...;Port=5432;Database=sentinelai;Username=...;Password=...;SSL Mode=Require` |
| `ConnectionStrings__Redis` | `<host>:<port>,password=...,ssl=True` |
| `ConnectionStrings__RabbitMq` | `amqps://user:pass@host:5671` |
| `Jwt__PrivateKeyBase64` / `Jwt__PublicKeyBase64` | RS256 PEM, base64 (generate as in `.env.example`) |
| `Google__ClientId` | `<id>.apps.googleusercontent.com` (optional) |
| `Cors__AllowedOrigins__0` | `https://your-frontend.vercel.app` |
| `ASPNETCORE_URLS` | `http://+:8080` (host maps to 443) |

**Database schema:** the host's managed Postgres won't run `infra/postgres/init.sql` automatically
(that only runs for the Docker container's first boot). For a managed DB, run `init.sql` once
against it (psql or a one-off job), then apply `infra/postgres/migrations/*` as needed. **Change the
seeded demo admin password** before any public exposure.

**CORS:** `Program.cs` reads `Cors:AllowedOrigins`; add the Vercel domain (and any custom domain).

---

## 3. Google OAuth for production

In the Google Cloud Console OAuth client, add the production origins:
- **Authorized JavaScript origins:** `https://your-frontend.vercel.app` (+ custom domain).
- **Authorized redirect URIs:** the same origins.
Set the same Client ID as `NEXT_PUBLIC_GOOGLE_CLIENT_ID` (frontend) and `Google__ClientId` (backend).

---

## 4. Go-live checklist

1. Provision managed Postgres, Redis, RabbitMQ; capture connection strings.
2. Generate production RS256 JWT keys; store as backend secrets.
3. Run `init.sql` against the managed Postgres; rotate the demo admin password.
4. Deploy the API container; confirm `GET /health` is green; note its public URL.
5. Set Vercel env (`NEXT_PUBLIC_API_URL` → API URL); deploy the frontend.
6. Add the Vercel origin to backend `Cors:AllowedOrigins`; redeploy the API.
7. (Optional) Configure Google OAuth origins + Client ID on both sides.
8. Smoke test: demo login → dashboard "Live" → run an agent event → alert streams → create incident.

## 5. Notes & risks

- **WebSockets:** verify the backend host supports long-lived WSS for SignalR (Railway/Render/Fly do).
- **RabbitMQ** is the one piece without a universal managed option on every host — CloudAMQP is the
  portable choice.
- A future managed Postgres migration story (EF Core migrations for all modules, not just init.sql)
  is the main hardening follow-up before scaling beyond a demo.
