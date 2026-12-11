-- Proves that the two logins have exactly the rights they should.
--
-- Run as the postgres superuser, from the solution root (C:\Dev\IspManager):
--   psql -U postgres -h localhost -d isp_manager -f database/setup/verify-database.sql
--
-- Everything runs in one transaction that is rolled back at the end, so nothing is left behind.
-- The script stops at the first unexpected result.

\set ON_ERROR_STOP on

BEGIN;

-- isp_owner can create tables: this is what migrations do.
SET ROLE isp_owner;
CREATE TABLE zz_privilege_check (id int PRIMARY KEY, note text);
\echo 'OK: isp_owner can CREATE tables'

-- isp_app can read and write data in a table that isp_owner created (the default privileges work) ...
SET ROLE isp_app;
INSERT INTO zz_privilege_check (id, note) VALUES (1, 'inserted by isp_app');
UPDATE zz_privilege_check SET note = 'updated by isp_app' WHERE id = 1;
SELECT id, note, current_user AS checked_as FROM zz_privilege_check;
DELETE FROM zz_privilege_check WHERE id = 1;
\echo 'OK: isp_app can SELECT, INSERT, UPDATE and DELETE'

-- ... but cannot change, remove, empty or create tables.
DO $$
BEGIN
    EXECUTE 'ALTER TABLE zz_privilege_check ADD COLUMN extra int';
    RAISE EXCEPTION 'FAIL: isp_app was able to ALTER a table';
EXCEPTION WHEN insufficient_privilege THEN
    RAISE NOTICE 'OK: isp_app cannot ALTER tables';
END
$$;

DO $$
BEGIN
    EXECUTE 'DROP TABLE zz_privilege_check';
    RAISE EXCEPTION 'FAIL: isp_app was able to DROP a table';
EXCEPTION WHEN insufficient_privilege THEN
    RAISE NOTICE 'OK: isp_app cannot DROP tables';
END
$$;

DO $$
BEGIN
    EXECUTE 'TRUNCATE zz_privilege_check';
    RAISE EXCEPTION 'FAIL: isp_app was able to TRUNCATE a table';
EXCEPTION WHEN insufficient_privilege THEN
    RAISE NOTICE 'OK: isp_app cannot TRUNCATE tables';
END
$$;

DO $$
BEGIN
    EXECUTE 'CREATE TABLE zz_should_not_exist (id int)';
    RAISE EXCEPTION 'FAIL: isp_app was able to CREATE a table';
EXCEPTION WHEN insufficient_privilege THEN
    RAISE NOTICE 'OK: isp_app cannot CREATE tables';
END
$$;

RESET ROLE;
ROLLBACK;

-- Settings that the create script applied
SELECT datname, pg_get_userbyid(datdba) AS owner, datlocprovider AS locale_provider, datlocale AS locale
FROM pg_database
WHERE datname = 'isp_manager';

SELECT rolname, rolsuper, rolcreatedb, rolcreaterole, rolcanlogin, rolconfig
FROM pg_roles
WHERE rolname IN ('isp_owner', 'isp_app')
ORDER BY rolname;

\echo 'All privilege checks passed.'
