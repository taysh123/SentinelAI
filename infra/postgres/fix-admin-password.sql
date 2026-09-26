-- Dev-only: regenerate admin password hash using pgcrypto.
-- Run once when the seeded hash doesn't match the expected password.
-- Password: AegisAdmin123!
UPDATE users
SET password_hash = crypt('AegisAdmin123!', gen_salt('bf', 12))
WHERE email = 'admin@aegis.local';
