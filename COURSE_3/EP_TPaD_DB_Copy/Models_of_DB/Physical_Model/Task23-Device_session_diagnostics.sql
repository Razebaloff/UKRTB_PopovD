-- Task23: read-only device-session diagnostics. Execute in the application's database.
-- No passwords, tokens or personal data are displayed.
SELECT current_database() AS database_name,current_user AS executed_as,
 to_regclass('public.hockey_device_session') IS NOT NULL AS session_table_exists,
 to_regprocedure('public.hockey_issue_device_session(bigint,uuid,bytea)') IS NOT NULL AS issue_exists,
 to_regprocedure('public.hockey_resolve_device_session(uuid,bytea)') IS NOT NULL AS resolve_exists,
 to_regprocedure('public.hockey_revoke_device_session(uuid,bytea)') IS NOT NULL AS revoke_exists;
SELECT p.proname, p.prosecdef AS security_definer,
 has_function_privilege(current_user,p.oid,'EXECUTE') AS current_user_can_execute,
 CASE WHEN to_regrole('hockey_runtime') IS NOT NULL THEN has_function_privilege('hockey_runtime',p.oid,'EXECUTE') END AS runtime_can_execute
FROM pg_catalog.pg_proc p JOIN pg_catalog.pg_namespace n ON n.oid=p.pronamespace
WHERE n.nspname='public' AND p.proname IN ('hockey_issue_device_session','hockey_resolve_device_session','hockey_revoke_device_session')
ORDER BY p.proname;
-- Run the following separately as the owner after confirming the table exists:
-- SELECT count(*) AS saved_sessions,count(DISTINCT id_account) AS saved_accounts FROM public.hockey_device_session;
