-- Дополнение физической модели. Выполнить после Task3 и Task6.
BEGIN;
CREATE TABLE IF NOT EXISTS public.hockey_account (
    id_account bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    id_human integer UNIQUE REFERENCES public.human(id_human) ON DELETE RESTRICT,
    login varchar(64) NOT NULL CHECK (length(btrim(login)) BETWEEN 1 AND 64),
    email varchar(254) NOT NULL CHECK (length(btrim(email)) BETWEEN 3 AND 254),
    password_salt bytea NOT NULL CHECK (octet_length(password_salt) >= 16),
    password_hash bytea NOT NULL CHECK (octet_length(password_hash) = 32),
    password_iterations integer NOT NULL CHECK (password_iterations BETWEEN 100000 AND 2000000),
    role varchar(20) NOT NULL DEFAULT 'user' CHECK (role IN ('user','manager','administrator')),
    registered_utc timestamptz NOT NULL DEFAULT now()
);
CREATE UNIQUE INDEX IF NOT EXISTS hockey_account_login_uq ON public.hockey_account (lower(login));
CREATE UNIQUE INDEX IF NOT EXISTS hockey_account_email_uq ON public.hockey_account (lower(email));
COMMIT;
-- Назначение ролей выполняется только доверенным администратором БД.
-- Не предоставлять пользователю приложения право UPDATE столбца role.
