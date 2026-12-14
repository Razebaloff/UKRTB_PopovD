-- Task26. After Task19, Task21, Task24. Run as database owner.
BEGIN;
CREATE OR REPLACE FUNCTION public.hockey_update_account_contact(p_id bigint,p_device uuid,p_digest bytea,
 p_oldlogin text,p_oldemail text,p_oldphone text,p_login text,p_email text,p_phone text)
RETURNS void LANGUAGE plpgsql SECURITY DEFINER SET search_path TO pg_catalog,pg_temp AS $$
DECLARE a public.hockey_account%ROWTYPE;
BEGIN
 IF p_login IS NULL OR length(btrim(p_login)) NOT BETWEEN 1 AND 64 OR p_login ~ '[[:cntrl:]]'
 OR p_email IS NULL OR length(p_email) NOT BETWEEN 3 AND 254 OR p_email !~ '^[^[:space:]@]+@[^[:space:]@]+$'
 OR p_phone IS NULL OR (p_phone<>'' AND p_phone !~ '^\+7[0-9]{10}$' AND p_phone IS DISTINCT FROM p_oldphone)
 THEN RAISE EXCEPTION 'Некорректные данные аккаунта'; END IF;
 SELECT * INTO a FROM public.hockey_account WHERE id_account=p_id FOR UPDATE;
 IF NOT FOUND OR NOT EXISTS(SELECT 1 FROM public.hockey_device_session s WHERE s.id_account=p_id AND s.device_id=p_device AND s.token_hash=p_digest)
 THEN RAISE EXCEPTION 'Сессия завершена. Войдите заново.'; END IF;
 IF a.login IS DISTINCT FROM p_oldlogin OR a.email IS DISTINCT FROM p_oldemail OR coalesce(a.phone,'') IS DISTINCT FROM p_oldphone
 THEN RAISE EXCEPTION 'Данные изменились. Откройте аккаунт заново.'; END IF;
 UPDATE public.hockey_account SET login=p_login,email=p_email,phone=nullif(p_phone,'') WHERE id_account=p_id;
 IF p_phone<>'' AND p_phone IS DISTINCT FROM p_oldphone THEN
  UPDATE public.hockey_account SET phone_verified_utc=now() WHERE id_account=p_id;
 END IF;
 DELETE FROM public.hockey_device_session WHERE id_account=p_id;
 INSERT INTO public.hockey_device_session(id_account,device_id,token_hash) VALUES(p_id,p_device,p_digest);
END $$;
REVOKE ALL ON FUNCTION public.hockey_update_account_contact(bigint,uuid,bytea,text,text,text,text,text,text) FROM PUBLIC;
GRANT EXECUTE ON FUNCTION public.hockey_update_account_contact(bigint,uuid,bytea,text,text,text,text,text,text) TO hockey_runtime;
COMMIT;
-- OTP and password confirmation are currently enforced by the trusted local client.
