-- Migration: add Google sign-in support to the users table (idempotent).
-- init.sql already includes these columns for fresh containers. Apply this only to an
-- existing database/volume that predates Google auth, e.g.:
--   docker exec -i sentinelai-postgres psql -U sentinel -d sentinelai < infra/postgres/migrations/20260614_users_google_auth.sql

ALTER TABLE users ALTER COLUMN password_hash DROP NOT NULL;
ALTER TABLE users ADD COLUMN IF NOT EXISTS auth_provider VARCHAR(20) NOT NULL DEFAULT 'local';
ALTER TABLE users ADD COLUMN IF NOT EXISTS google_sub TEXT;

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'users_google_sub_key'
    ) THEN
        ALTER TABLE users ADD CONSTRAINT users_google_sub_key UNIQUE (google_sub);
    END IF;
END $$;
