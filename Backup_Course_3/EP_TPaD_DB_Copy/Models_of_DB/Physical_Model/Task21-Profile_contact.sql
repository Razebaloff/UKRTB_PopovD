-- Task21: contact phone, after Task19. Execute as owner of the database objects.
BEGIN;
ALTER TABLE public.hockey_account ADD COLUMN IF NOT EXISTS phone varchar(16);
DO $$ BEGIN
 IF NOT EXISTS(SELECT 1 FROM pg_catalog.pg_constraint
 WHERE conrelid='public.hockey_account'::regclass AND conname='hockey_account_phone_format') THEN
  ALTER TABLE public.hockey_account ADD CONSTRAINT hockey_account_phone_format
   CHECK(phone IS NULL OR phone ~ '^\+[1-9][0-9]{6,14}$');
 END IF;
END $$;
-- One statement/transaction saves both FIO and phone. Existing profile API is kept.
CREATE OR REPLACE FUNCTION public.hockey_save_profile_contact(p_account bigint,p_last text,p_name text,p_middle text,p_phone text,p_role text)
RETURNS void LANGUAGE plpgsql SECURITY DEFINER SET search_path TO pg_catalog,pg_temp AS $$
DECLARE actual_role text; contact text:=nullif(btrim(coalesce(p_phone,'')),'');
BEGIN
 IF contact IS NOT NULL AND contact !~ '^\+[1-9][0-9]{6,14}$' THEN
  RAISE EXCEPTION 'Некорректный номер телефона';
 END IF;
 SELECT role INTO actual_role FROM public.hockey_account WHERE id_account=p_account FOR UPDATE;
 IF NOT FOUND OR actual_role IS DISTINCT FROM p_role THEN
  RAISE EXCEPTION 'Данные доступа изменились. Войдите заново.';
 END IF;
 PERFORM public.hockey_save_profile(p_account,p_last,p_name,p_middle);
 UPDATE public.hockey_account SET phone=contact WHERE id_account=p_account;
END $$;
REVOKE ALL ON FUNCTION public.hockey_save_profile_contact(bigint,text,text,text,text,text) FROM PUBLIC;
GRANT EXECUTE ON FUNCTION public.hockey_save_profile_contact(bigint,text,text,text,text,text) TO hockey_runtime;
COMMIT;
-- A phone is an optional unverified contact, not a credential. No uniqueness or OTP policy yet.
