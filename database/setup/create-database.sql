-- Creates the isp_manager database and its two logins.
--
-- Run as the postgres superuser, from the solution root (C:\Dev\IspManager):
--   psql -U postgres -h localhost -f database/setup/create-database.sql
--
-- Safe to run again: existing logins and the database are kept, and the settings and grants are re-applied.
-- Passwords are NOT set here. Set them afterwards in psql with \password, so they never end up in a file or in Git.

\set ON_ERROR_STOP on

\echo '1/4 Logins'
DO $$
BEGIN
    IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'isp_owner') THEN
        CREATE ROLE isp_owner LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE;
    END IF;
    IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'isp_app') THEN
        CREATE ROLE isp_app LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE;
    END IF;
END
$$;

COMMENT ON ROLE isp_owner IS 'IspManager: owns the schema; used only to apply migrations.';
COMMENT ON ROLE isp_app   IS 'IspManager: used by the app and the Worker service; reads and writes data, cannot change tables.';

-- A transaction left open (for example by a frozen app) would keep its row locks, such as the lock on the
-- receipt-number counter, and block every other cashier. End such sessions after 60 seconds.
ALTER ROLE isp_app SET idle_in_transaction_session_timeout = '60s';

\echo '2/4 Database'
-- CREATE DATABASE cannot run inside DO, so psql builds the statement and \gexec runs it only when the database is missing.
SELECT $create$
    CREATE DATABASE isp_manager
        OWNER = isp_owner
        TEMPLATE = template0
        ENCODING = 'UTF8'
        LOCALE_PROVIDER = builtin
        BUILTIN_LOCALE = 'C.UTF-8'
        LOCALE = 'C'
$create$
WHERE NOT EXISTS (SELECT FROM pg_database WHERE datname = 'isp_manager')
\gexec

COMMENT ON DATABASE isp_manager IS 'IspManager: ISP management system';

\echo '3/4 Connection rights'
\connect isp_manager

-- Only the two logins (and superusers) may connect to this database.
REVOKE ALL ON DATABASE isp_manager FROM PUBLIC;
GRANT CONNECT ON DATABASE isp_manager TO isp_app;

-- The public schema belongs to the database owner (isp_owner), so only isp_owner can create tables in it.
REVOKE ALL ON SCHEMA public FROM PUBLIC;
GRANT USAGE ON SCHEMA public TO isp_app;

\echo '4/4 Data rights for isp_app'
-- Tables and sequences that isp_owner creates from now on (that is, every migration) are readable and writable by isp_app.
ALTER DEFAULT PRIVILEGES FOR ROLE isp_owner IN SCHEMA public
    GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO isp_app;
ALTER DEFAULT PRIVILEGES FOR ROLE isp_owner IN SCHEMA public
    GRANT USAGE, SELECT ON SEQUENCES TO isp_app;

-- The same rights on anything that already exists (matters only when this script is run again later).
GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO isp_app;
GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO isp_app;

\echo 'Done. Next: set both passwords with \\password isp_owner and \\password isp_app'
