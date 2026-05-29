-- Dev-only: regenerate admin password hash using pgcrypto.
-- Run once when the seeded hash doesn't match the expected password.
-- Password: SentinelAdmin123!
UPDATE users
SET password_hash = crypt('SentinelAdmin123!', gen_salt('bf', 12))
WHERE email = 'admin@sentinelai.local';
