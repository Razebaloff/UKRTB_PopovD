-- Task24: verified recovery contacts and atomic password/session change.
-- Execute as owner after Task19 and Task21. Trusted educational client only:
-- OTP verification must be moved to a server for public deployment.
BEGIN;
ALTER TABLE public.hockey_account ADD COLUMN IF NOT EXISTS phone_verified_utc timestamptz;
CREATE OR REPLACE FUNCTION public.hockey_clear_phone_verification()
RETURNS trigger LANGUAGE plpgsql SET search_path TO pg_catalog,pg_temp AS $$
BEGIN
 IF NEW.phone IS DISTINCT FROM OLD.phone THEN NEW.phone_verified_utc:=NULL; END IF;
 RETURN NEW;
END $$;
DROP TRIGGER IF EXISTS hockey_clear_phone_verification ON public.hockey_account;
CREATE TRIGGER hockey_clear_phone_verification BEFORE UPDATE OF phone ON public.hockey_account
 FOR EACH ROW EXECUTE FUNCTION public.hockey_clear_phone_verification();
CREATE OR REPLACE FUNCTION public.hockey_mark_registration_phone(p_account bigint,p_phone text)
RETURNS void LANGUAGE plpgsql SECURITY DEFINER SET search_path TO pg_catalog,pg_temp AS $$
BEGIN
 UPDATE public.hockey_account SET phone_verified_utc=now()
 WHERE id_account=p_account AND role='user' AND phone=p_phone AND phone_verified_utc IS NULL
 AND registered_utc>=now()-interval '10 minutes';
 IF NOT FOUND THEN RAISE EXCEPTION 'Не удалось подтвердить номер регистрации'; END IF;
END $$;
CREATE OR REPLACE FUNCTION public.hockey_password_contacts(p_account bigint,p_device uuid,p_digest bytea)
RETURNS TABLE(email text,verified_phone text)
LANGUAGE sql STABLE SECURITY DEFINER SET search_path TO pg_catalog,pg_temp AS $$
 SELECT a.email::text,CASE WHEN a.phone_verified_utc IS NOT NULL THEN coalesce(a.phone,'')::text ELSE ''::text END
 FROM public.hockey_account a JOIN public.hockey_device_session s USING(id_account)
 WHERE a.id_account=p_account AND s.device_id=p_device AND s.token_hash=p_digest;
$$;
CREATE OR REPLACE FUNCTION public.hockey_change_password(p_account bigint,p_device uuid,p_digest bytea,
 p_channel text,p_contact text,p_salt bytea,p_hash bytea,p_iterations integer,p_keep boolean)
RETURNS void LANGUAGE plpgsql SECURITY DEFINER SET search_path TO pg_catalog,pg_temp AS $$
DECLARE a public.hockey_account%ROWTYPE;
BEGIN
 IF p_digest IS NULL OR octet_length(p_digest)<>32 OR p_salt IS NULL OR octet_length(p_salt)<>24
 OR p_hash IS NULL OR octet_length(p_hash)<>32 OR p_iterations IS NULL OR p_iterations NOT BETWEEN 100000 AND 2000000
 OR p_keep IS NULL OR p_contact IS NULL OR p_contact='' THEN RAISE EXCEPTION 'Некорректные данные смены пароля'; END IF;
 SELECT * INTO a FROM public.hockey_account WHERE id_account=p_account FOR UPDATE;
 IF NOT FOUND OR NOT EXISTS(SELECT 1 FROM public.hockey_device_session s
 WHERE s.id_account=p_account AND s.device_id=p_device AND s.token_hash=p_digest)
 THEN RAISE EXCEPTION 'Сессия завершена. Войдите заново.'; END IF;
 IF p_channel='email' THEN
  IF a.email IS DISTINCT FROM p_contact THEN RAISE EXCEPTION 'Контакт изменился. Запросите новый код.'; END IF;
 ELSIF p_channel='sms' THEN
  IF a.phone_verified_utc IS NULL OR a.phone IS DISTINCT FROM p_contact THEN RAISE EXCEPTION 'Номер не подтверждён или изменился.'; END IF;
 ELSE RAISE EXCEPTION 'Недопустимый канал подтверждения'; END IF;
 UPDATE public.hockey_account SET password_salt=p_salt,password_hash=p_hash,password_iterations=p_iterations WHERE id_account=p_account;
 -- Explicit deletion also covers a repeated hash; Task19 already invalidates on change.
 DELETE FROM public.hockey_device_session WHERE id_account=p_account;
 IF p_keep THEN INSERT INTO public.hockey_device_session(id_account,device_id,token_hash) VALUES(p_account,p_device,p_digest); END IF;
END $$;
REVOKE ALL ON FUNCTION public.hockey_clear_phone_verification(),
 public.hockey_mark_registration_phone(bigint,text),public.hockey_password_contacts(bigint,uuid,bytea),
 public.hockey_change_password(bigint,uuid,bytea,text,text,bytea,bytea,integer,boolean) FROM PUBLIC;
GRANT EXECUTE ON FUNCTION public.hockey_mark_registration_phone(bigint,text),public.hockey_password_contacts(bigint,uuid,bytea),
 public.hockey_change_password(bigint,uuid,bytea,text,text,bytea,bytea,integer,boolean) TO hockey_runtime;
COMMIT;
