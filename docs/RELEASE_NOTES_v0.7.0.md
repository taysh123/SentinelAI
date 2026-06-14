# SentinelAI v0.7.0 — Release Notes

**Theme:** Continue with Google (signup + login), launcher polish, and repo cleanup.

## Highlights

- **Sign in with Google (optional).** A third login option alongside the demo-analyst button and
  email/password. It acts as **both signup and login**: the first Google sign-in auto-creates a
  local SentinelAI user (role `analyst`, configurable); subsequent sign-ins log the same user back
  in. The product stays closed — there is still **no public Register page**.
  - Secure **ID-token flow** (Google Identity Services). The browser sends a Google ID token to
    `POST /api/v1/auth/google`; the API verifies it (signature, issuer, expiry, audience = your
    Client ID) with the official `Google.Apis.Auth` library, requires a verified email, then
    issues the **same** SentinelAI JWT + rotated refresh token as a normal login.
  - **You supply the Client ID** (env `GOOGLE_CLIENT_ID`). No platform-owned keys, **no client
    secret**. Unconfigured → the button is hidden and the endpoint reports "not configured";
    everything else is unchanged.
- **Launcher feels like an app.** Branded startup banner, Google-status line, a double-click
  `scripts/stop.bat`, and `scripts/Create-Shortcut.ps1` to add a Desktop shortcut.
- **Free AI mode + paid-AI architecture unchanged.** JWT, refresh-token rotation, protected
  routes, and auth hydration all keep working — Google just issues the same tokens.

## Changes

- **Schema:** `users.password_hash` is now nullable; new `auth_provider` and `google_sub` columns.
  Fresh containers get this automatically; existing volumes can apply
  `infra/postgres/migrations/20260614_users_google_auth.sql` (or reset with `stop.ps1 -Volumes`).
- **Backend:** `IGoogleTokenValidator` + `GoogleTokenValidator` (Google.Apis.Auth),
  `GoogleAuthOptions`, `AuthService.GoogleSignInAsync`, `POST /api/v1/auth/google`. Password login
  now rejects Google-only accounts (null password hash).
- **Frontend:** `GoogleSignInButton` (GIS via `next/script`), shown only when
  `NEXT_PUBLIC_GOOGLE_CLIENT_ID` is set; `authApi.google()`.
- **Distribution:** `GOOGLE_CLIENT_ID` flows to the API (env) and the frontend (Docker build arg).
- **Repo hygiene:** `.ai/` Claude Code skill caches are no longer tracked (now gitignored and
  excluded from the release zip).

## Upgrade / run

```powershell
./scripts/start.ps1            # or double-click scripts\start.bat
```

If upgrading an existing local database (pre-v0.7.0), reset it so the new columns apply:

```powershell
./scripts/stop.ps1 -Volumes
./scripts/start.ps1
```

To enable Google sign-in, follow the **“Sign in with Google (optional)”** section in `README.md`.
