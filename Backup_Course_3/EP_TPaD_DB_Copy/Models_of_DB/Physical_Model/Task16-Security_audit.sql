-- Task16: read-only audit. Run in MyDataBase as database owner after Task15.
-- No data changes; do not run as an application role with unknown grants.
SELECT current_database() AS database_name, current_user AS executing_role;
SELECT rolname, rolcanlogin, rolsuper, rolcreaterole, rolcreatedb, rolreplication, rolbypassrls
FROM pg_roles WHERE rolname IN ('hockey_app','hockey_runtime') ORDER BY rolname;

WITH checks(name,passed) AS (
 SELECT 'Application role exists and is not privileged', EXISTS(
 SELECT 1 FROM pg_roles WHERE rolname='hockey_app' AND rolcanlogin AND NOT (rolsuper OR rolcreaterole OR rolcreatedb OR rolreplication OR rolbypassrls))
 UNION ALL SELECT 'Runtime group cannot log in', EXISTS(SELECT 1 FROM pg_roles WHERE rolname='hockey_runtime' AND NOT rolcanlogin)
 UNION ALL SELECT 'Application inherits runtime', pg_has_role('hockey_app','hockey_runtime','USAGE')
 UNION ALL SELECT 'No schema CREATE', NOT has_schema_privilege('hockey_app','public','CREATE')
 UNION ALL SELECT 'No role modification', NOT has_column_privilege('hockey_app','public.hockey_account','role','UPDATE')
 UNION ALL SELECT 'No role at registration', NOT has_column_privilege('hockey_app','public.hockey_account','role','INSERT')
 UNION ALL SELECT 'No account deletion', NOT has_table_privilege('hockey_app','public.hockey_account','DELETE')
 UNION ALL SELECT 'No direct booking insert', NOT has_any_column_privilege('hockey_app','public.hockey_booking','INSERT')
 UNION ALL SELECT 'No direct booking update', NOT has_any_column_privilege('hockey_app','public.hockey_booking','UPDATE')
 UNION ALL SELECT 'No direct booking delete', NOT has_table_privilege('hockey_app','public.hockey_booking','DELETE')
 UNION ALL SELECT 'No direct booking truncate', NOT has_table_privilege('hockey_app','public.hockey_booking','TRUNCATE')
 UNION ALL SELECT 'No direct zone insert/update/delete/truncate',
 NOT (has_any_column_privilege('hockey_app','public.hockey_booking_zone','INSERT') OR has_any_column_privilege('hockey_app','public.hockey_booking_zone','UPDATE') OR has_table_privilege('hockey_app','public.hockey_booking_zone','DELETE,TRUNCATE'))
 UNION ALL SELECT 'No role assignment function', NOT has_function_privilege('hockey_app','public.hockey_set_role(bigint,bigint,text)','EXECUTE')
 UNION ALL SELECT 'Registration permitted', has_column_privilege('hockey_app','public.hockey_account','login','INSERT')
 UNION ALL SELECT 'Profile function permitted', has_function_privilege('hockey_app','public.hockey_save_profile(bigint,text,text,text)','EXECUTE')
 UNION ALL SELECT 'Create booking function permitted', has_function_privilege('hockey_app','public.hockey_create_booking(uuid,bigint,date,integer,integer,text)','EXECUTE')
 UNION ALL SELECT 'Change booking function permitted', has_function_privilege('hockey_app','public.hockey_change_booking(bigint,uuid,text,text,numeric)','EXECUTE')
 UNION ALL SELECT 'Order report permitted', has_table_privilege('hockey_app','public.hockey_order_report','SELECT')
 UNION ALL SELECT 'Privileged functions have fixed search path', (
 SELECT count(*)=3 AND coalesce(bool_and(p.prosecdef AND 'search_path=pg_catalog, pg_temp'=ANY(p.proconfig)),false)
 FROM pg_proc p JOIN pg_namespace n ON n.oid=p.pronamespace
 WHERE n.nspname='public' AND p.oid IN (
 'public.hockey_save_profile(bigint,text,text,text)'::regprocedure,
 'public.hockey_create_booking(uuid,bigint,date,integer,integer,text)'::regprocedure,
 'public.hockey_change_booking(bigint,uuid,text,text,numeric)'::regprocedure))
)
SELECT name AS check_name, CASE WHEN passed THEN 'PASS' ELSE 'FAIL' END AS result FROM checks ORDER BY name;
