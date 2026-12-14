-- Task19. Выполнять владельцем БД после Task15/Task17.
-- Существующие учётные записи и заказы не изменяются.
BEGIN;
CREATE TABLE IF NOT EXISTS public.hockey_device_session(
 id_account bigint NOT NULL REFERENCES public.hockey_account(id_account) ON DELETE CASCADE,
 device_id uuid NOT NULL,
 token_hash bytea NOT NULL UNIQUE CHECK(octet_length(token_hash)=32),
 issued_utc timestamptz NOT NULL DEFAULT now(),
 PRIMARY KEY(id_account,device_id)
);
REVOKE ALL ON public.hockey_device_session FROM PUBLIC,hockey_runtime;

-- Существующая архитектура: доверенный runtime выдаёт сессию только после
-- подтверждения пароля и OTP в клиенте. Не является независимым сервером аутентификации.
CREATE OR REPLACE FUNCTION public.hockey_issue_device_session(p_account bigint,p_device uuid,p_hash bytea)
RETURNS void LANGUAGE plpgsql SECURITY DEFINER SET search_path TO pg_catalog,pg_temp AS $$
BEGIN
 IF p_device IS NULL OR p_hash IS NULL OR octet_length(p_hash)<>32 THEN
  RAISE EXCEPTION 'Некорректная сессия устройства';
 END IF;
 PERFORM 1 FROM public.hockey_account WHERE id_account=p_account FOR SHARE;
 IF NOT FOUND THEN RAISE EXCEPTION 'Учётная запись не найдена'; END IF;
 INSERT INTO public.hockey_device_session(id_account,device_id,token_hash)
 VALUES(p_account,p_device,p_hash)
 ON CONFLICT(id_account,device_id) DO UPDATE SET token_hash=excluded.token_hash,issued_utc=now();
END $$;

CREATE OR REPLACE FUNCTION public.hockey_resolve_device_session(p_device uuid,p_hash bytea)
RETURNS TABLE(id_account bigint,login text,role text,last_name text,first_name text,middle_name text,email text)
LANGUAGE sql STABLE SECURITY DEFINER SET search_path TO pg_catalog,pg_temp AS $$
 SELECT a.id_account,a.login::text,a.role::text,coalesce(h.last_name,'')::text,
        coalesce(h.name,'')::text,coalesce(h.middle_name,'')::text,a.email::text
 FROM public.hockey_device_session s
 JOIN public.hockey_account a ON a.id_account=s.id_account
 LEFT JOIN public.human h ON h.id_human=a.id_human
 WHERE s.device_id=p_device AND s.token_hash=p_hash;
$$;

CREATE OR REPLACE FUNCTION public.hockey_revoke_device_session(p_device uuid,p_hash bytea)
RETURNS void LANGUAGE sql SECURITY DEFINER SET search_path TO pg_catalog,pg_temp AS $$
 DELETE FROM public.hockey_device_session WHERE device_id=p_device AND token_hash=p_hash;
$$;

CREATE OR REPLACE FUNCTION public.hockey_invalidate_device_sessions()
RETURNS trigger LANGUAGE plpgsql SECURITY DEFINER SET search_path TO pg_catalog,pg_temp AS $$
BEGIN
 IF ROW(OLD.login,OLD.email,OLD.role,OLD.password_salt,OLD.password_hash,OLD.password_iterations)
    IS DISTINCT FROM ROW(NEW.login,NEW.email,NEW.role,NEW.password_salt,NEW.password_hash,NEW.password_iterations) THEN
  DELETE FROM public.hockey_device_session WHERE id_account=NEW.id_account;
 END IF;
 RETURN NEW;
END $$;
DROP TRIGGER IF EXISTS hockey_account_invalidate_device_sessions ON public.hockey_account;
CREATE TRIGGER hockey_account_invalidate_device_sessions
 AFTER UPDATE OF login,email,role,password_salt,password_hash,password_iterations ON public.hockey_account
 FOR EACH ROW EXECUTE FUNCTION public.hockey_invalidate_device_sessions();
REVOKE ALL ON FUNCTION public.hockey_issue_device_session(bigint,uuid,bytea),
 public.hockey_resolve_device_session(uuid,bytea),public.hockey_revoke_device_session(uuid,bytea),
 public.hockey_invalidate_device_sessions() FROM PUBLIC;
GRANT EXECUTE ON FUNCTION public.hockey_issue_device_session(bigint,uuid,bytea),
 public.hockey_resolve_device_session(uuid,bytea),public.hockey_revoke_device_session(uuid,bytea) TO hockey_runtime;
COMMIT;
-- Токены действуют до выхода, отзыва или изменения учётных данных/роли.
-- Пароли, коды и исходные токены не хранятся в таблице сессий.
