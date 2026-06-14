# SentinelAI — Go-Live on Railway (backend) + Vercel (frontend)

Concrete go-live steps for the recommended path. See `docs/DEPLOYMENT.md` for the host comparison.
**Nothing here has been executed** — every step needs your accounts/credentials. Actions that
*must* be done by you are marked **[USER]**.

## Why Railway

| Host | API container | Postgres | Redis | RabbitMQ | WebSockets | Notes |
|---|---|---|---|---|---|---|
| **Railway** ✅ | Dockerfile deploy | managed plugin | managed plugin | template or CloudAMQP | yes | One project for everything; simplest |
| Render | yes | managed | managed | CloudAMQP | yes | Clean, similar effort |
| Fly.io | yes | Fly Postgres | Upstash | CloudAMQP | yes | Global/cheap; more CLI |
| Azure App Service | yes | Azure DB for PG | Azure Cache | CloudAMQP/container | yes | Enterprise; most config |

Railway runs the **API container + Postgres + Redis in one project**; RabbitMQ via a template or
CloudAMQP. The frontend stays on Vercel.

---

## Verified configuration (this is what the app actually reads)

| Concern | Source (verified) | Production value |
|---|---|---|
| CORS origins | `Program.cs:42` → `Cors:AllowedOrigins` (array) | env `Cors__AllowedOrigins__0 = https://<your>.vercel.app` |
| Postgres | `appsettings.json:22` `ConnectionStrings:Postgres` (Npgsql key=value) | env `ConnectionStrings__Postgres` |
| Redis | `Program.cs:170` `ConnectionStrings:Redis` (StackExchange format) | env `ConnectionStrings__Redis` |
| RabbitMQ | `Program.cs:107` `ConnectionStrings:RabbitMq` (parsed as a URI) | env `ConnectionStrings__RabbitMq` |
| JWT (RS256) | `JwtTokenService` + `Auth.Infrastructure/ServiceExtensions.cs` → `Jwt:PrivateKeyBase64` / `Jwt:PublicKeyBase64` | env `Jwt__PrivateKeyBase64` / `Jwt__PublicKeyBase64` |
| Google sign-in | `Auth.Infrastructure` → `Google:ClientId` | env `Google__ClientId` (optional) |
| API container | `infra/docker/api.Dockerfile` (EXPOSE 8080, `dotnet SentinelAI.Api.dll`) | build from repo root, this Dockerfile |
| Frontend build | `infra/docker/frontend.Dockerfile` (standalone) + `next.config.ts` rewrites | on Vercel (no Docker) |

> Config is case-insensitive, so `ConnectionStrings__RabbitMq` matches `GetConnectionString("RabbitMq")`.

---

## Backend on Railway — steps

1. **[USER]** Create a Railway account + a new **project** from the GitHub repo.
2. **API service:** Settings → Build → **Dockerfile path** `infra/docker/api.Dockerfile`, **root
   directory** `/` (the Dockerfile copies from `src/`). Networking → **target port `8080`**.
3. **[USER]** Add the **PostgreSQL** and **Redis** plugins to the project.
4. **RabbitMQ:** add a Railway RabbitMQ template **or** create a free **CloudAMQP** instance and
   copy its URL. (See the TLS note below.)
5. **[USER]** Generate RS256 JWT keys locally and base64-encode them (same as `.env.example`):
   ```powershell
   ./scripts/start.ps1   # if you have a local .env it already generated keys you can reuse
   # or: openssl genrsa -out private.pem 2048; openssl rsa -in private.pem -pubout -out public.pem
   ```
6. **API service variables** (use Railway's `${{Service.VAR}}` references so they stay in sync):
   ```
   ASPNETCORE_ENVIRONMENT      = Production
   ASPNETCORE_URLS             = http://0.0.0.0:8080
   ConnectionStrings__Postgres = Host=${{Postgres.PGHOST}};Port=${{Postgres.PGPORT}};Database=${{Postgres.PGDATABASE}};Username=${{Postgres.PGUSER}};Password=${{Postgres.PGPASSWORD}};SSL Mode=Require;Trust Server Certificate=true
   ConnectionStrings__Redis    = ${{Redis.REDISHOST}}:${{Redis.REDISPORT}},password=${{Redis.REDISPASSWORD}},abortConnect=false
   ConnectionStrings__RabbitMq = <amqp(s) URL from CloudAMQP / Railway RabbitMQ>
   Jwt__PrivateKeyBase64       = <base64 of private.pem>
   Jwt__PublicKeyBase64        = <base64 of public.pem>
   Cors__AllowedOrigins__0     = https://<your-frontend>.vercel.app
   Google__ClientId            = <optional: your-id.apps.googleusercontent.com>
   ```
7. **[USER] Initialize the database** (Railway's managed Postgres does NOT auto-run `init.sql`):
   ```powershell
   # connect with the plugin's psql string, then:
   psql "<railway postgres url>" -f infra/postgres/init.sql
   ```
   Then **rotate the seeded demo admin password** (the `init.sql` default is for local/demo only):
   ```sql
   UPDATE users SET password_hash = crypt('<a-strong-password>', gen_salt('bf',12))
   WHERE email = 'admin@sentinelai.local';
   ```
8. Deploy. Confirm `GET https://<api>.up.railway.app/health` returns `Healthy`. Note the API URL.

### RabbitMQ TLS note (important)
`Program.cs` configures the MassTransit host from the URI **without** `h.UseSsl(...)`. So an
**`amqp://` (non-TLS)** endpoint works as-is; an **`amqps://` (TLS)** endpoint needs a one-line
change (`h.UseSsl(s => { })`) in the `UsingRabbitMq` host block. For a demo, use the plain `amqp`
URL; for production TLS, add `UseSsl` first. *(Tracked as a v1.0 hardening item.)*

---

## Frontend on Vercel — steps

1. **[USER]** Import the repo into Vercel; set **Root Directory = `frontend`** (Next.js auto-detected).
2. **Environment variables:**
   ```
   NEXT_PUBLIC_API_URL          = https://<api>.up.railway.app
   NEXT_PUBLIC_GOOGLE_CLIENT_ID = <optional: same Google Client ID>
   ```
   `NEXT_PUBLIC_*` are baked at build time → **redeploy** after changing them.
3. Deploy. The browser calls the API and opens `wss://<api>.up.railway.app/hubs/{alerts,incidents}`
   directly (Vercel does not proxy long-lived WebSockets — this is by design; `NEXT_PUBLIC_API_URL`
   points at the public backend).
4. **[USER]** Add the Vercel origin to the API's `Cors__AllowedOrigins__0` (step 6) and redeploy the API.

---

## Google sign-in for production (optional)
**[USER]** In Google Cloud Console → your OAuth client:
- **Authorized JavaScript origins:** `https://<your-frontend>.vercel.app`
- **Authorized redirect URIs:** the same origin
- Use the same Client ID for `NEXT_PUBLIC_GOOGLE_CLIENT_ID` (Vercel) and `Google__ClientId` (Railway).

---

## Go-live checklist
- [ ] **[USER]** Railway project + Postgres + Redis + RabbitMQ provisioned.
- [ ] **[USER]** RS256 JWT keys generated and set as Railway secrets.
- [ ] **[USER]** `init.sql` run against managed Postgres; demo admin password rotated.
- [ ] **[USER]** API deployed; `/health` green; URL captured.
- [ ] **[USER]** Vercel project deployed with `NEXT_PUBLIC_API_URL` set.
- [ ] **[USER]** Vercel origin added to API CORS; API redeployed.
- [ ] (optional) **[USER]** Google OAuth origins + Client ID configured on both sides.
- [ ] Smoke test: demo login → dashboard "Live" → run an agent event → alert streams → create incident.

## What the assistant can/can't do here
- ✅ Can: prepare configs/docs, build the release zip, verify the app config keys.
- ❌ Cannot: create Railway/Vercel/CloudAMQP/Google accounts, run `vercel login`, set cloud secrets,
  or run `init.sql` against your managed DB — all require **your** credentials. Every such step above
  is marked **[USER]**.
