-- Выполняет доверенный владелец объектов БД / администратор PostgreSQL.
-- Групповая роль без LOGIN; отдельную LOGIN-роль включить в неё вручную.
BEGIN;
DO $$ BEGIN IF NOT EXISTS(SELECT 1 FROM pg_roles WHERE rolname='hockey_runtime') THEN CREATE ROLE hockey_runtime NOLOGIN; END IF; END $$;
GRANT USAGE ON SCHEMA public TO hockey_runtime;
GRANT SELECT ON public.human,public.hockey_account,public.hockey_zone_tariff,public.hockey_booking,
 public.hockey_booking_zone,public.order_on_rent,public.rent_session,public.accept,public.hockey_order_report TO hockey_runtime;
GRANT INSERT(login,email,password_salt,password_hash,password_iterations) ON public.hockey_account TO hockey_runtime;
GRANT USAGE ON SEQUENCE public.hockey_account_id_account_seq TO hockey_runtime;
-- DML операций выполняется функциями владельца; SET search_path исключает подмену объектов.
ALTER FUNCTION public.hockey_save_profile(bigint,text,text,text) SECURITY DEFINER SET search_path TO pg_catalog,pg_temp;
ALTER FUNCTION public.hockey_create_booking(uuid,bigint,date,integer,integer,text) SECURITY DEFINER SET search_path TO pg_catalog,pg_temp;
ALTER FUNCTION public.hockey_change_booking(bigint,uuid,text,text,numeric) SECURITY DEFINER SET search_path TO pg_catalog,pg_temp;
ALTER FUNCTION public.hockey_set_role(bigint,bigint,text) SECURITY DEFINER SET search_path TO pg_catalog,pg_temp;
REVOKE ALL ON FUNCTION public.hockey_save_profile(bigint,text,text,text),public.hockey_create_booking(uuid,bigint,date,integer,integer,text),
 public.hockey_change_booking(bigint,uuid,text,text,numeric),public.hockey_set_role(bigint,bigint,text) FROM PUBLIC;
GRANT EXECUTE ON FUNCTION public.hockey_save_profile(bigint,text,text,text),public.hockey_create_booking(uuid,bigint,date,integer,integer,text),
 public.hockey_change_booking(bigint,uuid,text,text,numeric),public.hockey_set_role(bigint,bigint,text) TO hockey_runtime;
COMMIT;
-- Учебное ограничение: actor ID передаётся доверенным клиентом, не является серверным токеном.
