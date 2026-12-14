-- Deploy_HockeyCentre.sql
-- PostgreSQL 18. Выполнять целиком один раз в Query Tool пустой БД HockeyCentre.
-- Подключение: postgres либо владелец БД с правом CREATEROLE.
-- Одна транзакция: при ошибке выполнить ROLLBACK; и устранить причину.
-- Исходные SQL-файлы не изменены. Исключены диагностика, тесты, backup и очистка заказов.
-- Создаются тестовые данные, но не восстанавливаются реальные аккаунты/заказы.
-- LOGIN-роль hockey_app и её пароль настраиваются отдельно; секретов в файле нет.

BEGIN;
SET LOCAL search_path = public;
DO $deploy_guard$
BEGIN
 IF current_database() <> 'HockeyCentre' THEN
  RAISE EXCEPTION 'Выберите базу данных HockeyCentre (текущая: %)', current_database();
 END IF;
 IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema='public' AND table_type='BASE TABLE') THEN
  RAISE EXCEPTION 'Развёртывание разрешено только в пустой схеме public';
 END IF;
END $deploy_guard$;

-- =====================================================================
-- 1/15: Task3-Physical_model.sql
-- Source blob: 3bf2f42e4eb51e292a9aa8fa017f55a808ebd335
-- =====================================================================
-- LPPopov: запись на дополнительные тренировки по хоккею.
-- Источник: логическая модель и концептуальная PNG, commit f1821d2.
-- В pgAdmin выберите базу HockeyCentre, откройте Query Tool и выполните файл целиком.
-- Запускать один раз, до создания одноимённых таблиц в схеме public.
-- Линейные размеры указаны в метрах, масса в кг, цены в рублях.

-- BEGIN is managed by Deploy_HockeyCentre.sql
SET LOCAL search_path = public;

CREATE TABLE human (
    id_human INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    last_name VARCHAR(100) NOT NULL CHECK (btrim(last_name) <> ''),
    name VARCHAR(100) NOT NULL CHECK (btrim(name) <> ''),
    middle_name VARCHAR(100)
);

CREATE TABLE size (
    id_size INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    length NUMERIC(10,3) NOT NULL CHECK (length > 0),
    width NUMERIC(10,3) NOT NULL CHECK (width > 0),
    height NUMERIC(10,3) NOT NULL CHECK (height > 0)
);

CREATE TABLE hockey_gates (
    id_hockey_gates INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    depth NUMERIC(10,3) NOT NULL CHECK (depth > 0),
    length NUMERIC(10,3) NOT NULL CHECK (length > 0),
    width NUMERIC(10,3) NOT NULL CHECK (width > 0),
    height NUMERIC(10,3) NOT NULL CHECK (height > 0),
    grid BOOLEAN NOT NULL,
    quantity INTEGER NOT NULL CHECK (quantity >= 0)
);

CREATE TABLE cones_pack (
    id_cones_pack INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    quantity INTEGER NOT NULL CHECK (quantity >= 0),
    length NUMERIC(10,3) NOT NULL CHECK (length > 0),
    width NUMERIC(10,3) NOT NULL CHECK (width > 0),
    height NUMERIC(10,3) NOT NULL CHECK (height > 0)
);

CREATE TABLE pack_washers (
    id_pack_washers INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    quantity INTEGER NOT NULL CHECK (quantity >= 0),
    length NUMERIC(10,3) NOT NULL CHECK (length > 0),
    width NUMERIC(10,3) NOT NULL CHECK (width > 0),
    weight_kg NUMERIC(10,3) NOT NULL CHECK (weight_kg > 0),
    height NUMERIC(10,3) NOT NULL CHECK (height > 0),
    type VARCHAR(50) NOT NULL CHECK (btrim(type) <> '')
);

CREATE TABLE sports_equipment (
    id_sports_equipment INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    id_hockey_gates INTEGER NOT NULL UNIQUE
        REFERENCES hockey_gates (id_hockey_gates) ON DELETE RESTRICT,
    id_cones_pack INTEGER NOT NULL UNIQUE
        REFERENCES cones_pack (id_cones_pack) ON DELETE RESTRICT,
    id_pack_washers INTEGER NOT NULL UNIQUE
        REFERENCES pack_washers (id_pack_washers) ON DELETE RESTRICT
);

CREATE TABLE training_zone (
    id_training_zone INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    id_size INTEGER NOT NULL
        REFERENCES size (id_size) ON DELETE RESTRICT,
    id_sports_equipment INTEGER NOT NULL
        REFERENCES sports_equipment (id_sports_equipment) ON DELETE RESTRICT,
    number INTEGER NOT NULL CHECK (number > 0)
);

CREATE TABLE service (
    id_service INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    id_training_zone INTEGER NOT NULL
        REFERENCES training_zone (id_training_zone) ON DELETE RESTRICT
);

CREATE TABLE rent_session (
    id_rent_session INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    id_service INTEGER NOT NULL
        REFERENCES service (id_service) ON DELETE RESTRICT,
    price NUMERIC(12,2) NOT NULL CHECK (price >= 0),
    start_time TIMESTAMP NOT NULL,
    end_time TIMESTAMP NOT NULL,
    duration INTERVAL GENERATED ALWAYS AS (end_time - start_time) STORED,
    CHECK (end_time > start_time)
);

CREATE TABLE accept (
    id_accept INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    condition VARCHAR(30) NOT NULL CHECK (btrim(condition) <> '')
);

CREATE TABLE reserve_on_order (
    id_reserve_on_order INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    price NUMERIC(12,2) NOT NULL CHECK (price >= 0)
);

CREATE TABLE order_on_rent (
    id_order_on_rent INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    id_human INTEGER NOT NULL
        REFERENCES human (id_human) ON DELETE RESTRICT,
    id_accept INTEGER NOT NULL UNIQUE
        REFERENCES accept (id_accept) ON DELETE RESTRICT,
    id_reserve_on_order INTEGER NOT NULL UNIQUE
        REFERENCES reserve_on_order (id_reserve_on_order) ON DELETE RESTRICT,
    id_rent_session INTEGER NOT NULL
        REFERENCES rent_session (id_rent_session) ON DELETE RESTRICT
);

-- COMMIT is managed by Deploy_HockeyCentre.sql

-- После выполнения в Data Output появятся 12 созданных таблиц и числа их ключей.
SELECT
    t.table_name,
    (SELECT COUNT(*)
     FROM information_schema.table_constraints AS c
     WHERE c.table_schema = t.table_schema
       AND c.table_name = t.table_name
       AND c.constraint_type = 'PRIMARY KEY') AS primary_keys,
    (SELECT COUNT(*)
     FROM information_schema.table_constraints AS c
     WHERE c.table_schema = t.table_schema
       AND c.table_name = t.table_name
       AND c.constraint_type = 'FOREIGN KEY') AS foreign_keys
FROM information_schema.tables AS t
WHERE t.table_schema = 'public'
  AND t.table_type = 'BASE TABLE'
  AND t.table_name IN (
      'human', 'size', 'hockey_gates', 'cones_pack', 'pack_washers',
      'sports_equipment', 'training_zone', 'service', 'rent_session',
      'accept', 'reserve_on_order', 'order_on_rent'
  )
ORDER BY t.table_name;

-- =====================================================================
-- 2/15: Task6-Add_in_DB_100_write.sql
-- Source blob: 081b872124eb5c58efc4599ea85e04faf0d0a209
-- =====================================================================
-- Задание 6. Учебные данные для хоккейного центра: ровно 100 строк в каждой таблице.
-- Всего: 12 таблиц и 1200 строк. Все имена, цены и характеристики вымышлены.
-- Сначала выполните Physical_Model_Draft.sql. Повторно создавать таблицы не нужно.
-- Затем в Query Tool базы HockeyCentre выполните ЭТОТ файл целиком.
-- Таблицы должны быть пустыми. Если данные уже есть, скрипт остановится.
-- При ошибке выполните ROLLBACK; перед следующим запуском.

-- BEGIN is managed by Deploy_HockeyCentre.sql
SET LOCAL search_path = public;

-- Исключаем изменение таблиц другими подключениями во время заполнения.
LOCK TABLE human, size, hockey_gates, cones_pack, pack_washers,
    sports_equipment, training_zone, service, rent_session,
    accept, reserve_on_order, order_on_rent
    IN SHARE ROW EXCLUSIVE MODE;

DO $$
DECLARE
    i INTEGER;
    v_table TEXT;
    v_count BIGINT;
    v_tables TEXT[] := ARRAY[
        'human', 'size', 'hockey_gates', 'cones_pack', 'pack_washers',
        'sports_equipment', 'training_zone', 'service', 'rent_session',
        'accept', 'reserve_on_order', 'order_on_rent'
    ];

    v_last_names TEXT[] := ARRAY[
        'Иванов', 'Петров', 'Сидоров', 'Смирнов', 'Кузнецов',
        'Попов', 'Васильев', 'Соколов', 'Михайлов', 'Новиков',
        'Фёдоров', 'Морозов', 'Волков', 'Алексеев', 'Лебедев',
        'Семёнов', 'Егоров', 'Павлов', 'Козлов', 'Степанов'
    ];
    v_names TEXT[] := ARRAY['Александр', 'Дмитрий', 'Максим', 'Иван', 'Артём'];
    v_middle_names TEXT[] := ARRAY[
        'Александрович', 'Дмитриевич', 'Сергеевич', 'Андреевич', 'Иванович',
        'Михайлович', 'Алексеевич', 'Павлович', 'Владимирович', 'Николаевич'
    ];
    -- Это примеры состояний, а не новый перечень ограничений в структуре БД.
    v_conditions TEXT[] := ARRAY['Новый', 'Подтверждён', 'Отменён'];

    v_human_id INTEGER;
    v_size_id INTEGER;
    v_gates_id INTEGER;
    v_cones_id INTEGER;
    v_washers_id INTEGER;
    v_equipment_id INTEGER;
    v_zone_id INTEGER;
    v_service_id INTEGER;
    v_session_id INTEGER;
    v_accept_id INTEGER;
    v_reserve_id INTEGER;

    -- Сохраняем фактически выданные ID: они не обязаны начинаться с единицы.
    v_human_ids INTEGER[] := ARRAY[]::INTEGER[];
    v_session_ids INTEGER[] := ARRAY[]::INTEGER[];
    v_session_prices NUMERIC[] := ARRAY[]::NUMERIC[];
    v_session_index INTEGER;
    v_start TIMESTAMP;
    v_minutes INTEGER;
    v_price NUMERIC(12,2);
BEGIN
    -- Проверяем пустоту всех таблиц до первой вставки.
    FOREACH v_table IN ARRAY v_tables LOOP
        EXECUTE format('SELECT COUNT(*) FROM public.%I', v_table) INTO v_count;
        IF v_count <> 0 THEN
            RAISE EXCEPTION
                'Таблица public.% уже содержит % строк. Нужны пустые таблицы.',
                v_table, v_count;
        END IF;
    END LOOP;

    -- Сначала создаём людей, инвентарь, зоны, услуги и сеансы.
    FOR i IN 1..100 LOOP
        INSERT INTO human (last_name, name, middle_name)
        VALUES (
            v_last_names[1 + (i - 1) % 20],
            v_names[1 + (i - 1) / 20],
            v_middle_names[1 + (i - 1) % 10]
        )
        RETURNING id_human INTO v_human_id;
        v_human_ids[i] := v_human_id;

        -- Размеры в метрах. Повторение характеристик у разных записей допустимо.
        INSERT INTO size (length, width, height)
        VALUES (25 + (i - 1) % 4 * 5, 12 + (i - 1) % 4 * 2, 5.5)
        RETURNING id_size INTO v_size_id;

        INSERT INTO hockey_gates (depth, length, width, height, grid, quantity)
        VALUES (1.12, 1.83, 1.83, 1.22, i % 10 <> 0, 1 + i % 2)
        RETURNING id_hockey_gates INTO v_gates_id;

        INSERT INTO cones_pack (quantity, length, width, height)
        VALUES (10 + (i - 1) % 5 * 5, 0.20, 0.20, 0.30)
        RETURNING id_cones_pack INTO v_cones_id;

        INSERT INTO pack_washers (quantity, length, width, weight_kg, height, type)
        VALUES (
            20 + (i - 1) % 5 * 5, 0.076, 0.076,
            CASE WHEN i % 2 = 0 THEN 0.170 ELSE 0.160 END,
            0.025,
            CASE WHEN i % 2 = 0 THEN 'Игровая' ELSE 'Тренировочная' END
        )
        RETURNING id_pack_washers INTO v_washers_id;

        INSERT INTO sports_equipment (id_hockey_gates, id_cones_pack, id_pack_washers)
        VALUES (v_gates_id, v_cones_id, v_washers_id)
        RETURNING id_sports_equipment INTO v_equipment_id;

        INSERT INTO training_zone (id_size, id_sports_equipment, number)
        VALUES (v_size_id, v_equipment_id, i)
        RETURNING id_training_zone INTO v_zone_id;

        INSERT INTO service (id_training_zone)
        VALUES (v_zone_id)
        RETURNING id_service INTO v_service_id;

        -- 100 сеансов: по 5 в день с 1 по 20 ноября 2026 года.
        v_start := TIMESTAMP '2026-11-01 08:00:00'
            + ((i - 1) / 5) * INTERVAL '1 day'
            + ((i - 1) % 5) * INTERVAL '2 hours';
        v_minutes := CASE WHEN i % 2 = 0 THEN 90 ELSE 60 END;
        v_price := 1000 + (i - 1) % 10 * 150;

        -- duration вычисляется самой БД; передавать его не нужно.
        INSERT INTO rent_session (id_service, price, start_time, end_time)
        VALUES (
            v_service_id, v_price, v_start,
            v_start + v_minutes * INTERVAL '1 minute'
        )
        RETURNING id_rent_session INTO v_session_id;
        v_session_ids[i] := v_session_id;
        v_session_prices[i] := v_price;
    END LOOP;

    -- 100 заказов распределяем между 75 людьми и 80 сеансами.
    -- Есть повторные заказы людей и свободные сеансы для проверки запросов.
    FOR i IN 1..100 LOOP
        v_session_index := 1 + (i - 1) % 80;

        INSERT INTO accept (condition)
        VALUES (v_conditions[1 + (i - 1) % 3])
        RETURNING id_accept INTO v_accept_id;

        INSERT INTO reserve_on_order (price)
        VALUES (v_session_prices[v_session_index])
        RETURNING id_reserve_on_order INTO v_reserve_id;

        INSERT INTO order_on_rent (
            id_human, id_accept, id_reserve_on_order, id_rent_session
        )
        VALUES (
            v_human_ids[1 + (i - 1) % 75],
            v_accept_id, v_reserve_id, v_session_ids[v_session_index]
        );
    END LOOP;

    -- Проверяем точное количество строк до фиксации транзакции.
    FOREACH v_table IN ARRAY v_tables LOOP
        EXECUTE format('SELECT COUNT(*) FROM public.%I', v_table) INTO v_count;
        IF v_count <> 100 THEN
            RAISE EXCEPTION
                'Таблица public.%: ожидалось 100 строк, получено %.',
                v_table, v_count;
        END IF;
    END LOOP;
END;
$$;

-- COMMIT is managed by Deploy_HockeyCentre.sql

-- Data Output: 12 строк; в каждой строке row_count = 100.
-- Считаем каждую таблицу отдельно, чтобы соединения не умножали строки.
SELECT 'human' AS table_name, COUNT(*) AS row_count FROM public.human
UNION ALL SELECT 'size', COUNT(*) FROM public.size
UNION ALL SELECT 'hockey_gates', COUNT(*) FROM public.hockey_gates
UNION ALL SELECT 'cones_pack', COUNT(*) FROM public.cones_pack
UNION ALL SELECT 'pack_washers', COUNT(*) FROM public.pack_washers
UNION ALL SELECT 'sports_equipment', COUNT(*) FROM public.sports_equipment
UNION ALL SELECT 'training_zone', COUNT(*) FROM public.training_zone
UNION ALL SELECT 'service', COUNT(*) FROM public.service
UNION ALL SELECT 'rent_session', COUNT(*) FROM public.rent_session
UNION ALL SELECT 'accept', COUNT(*) FROM public.accept
UNION ALL SELECT 'reserve_on_order', COUNT(*) FROM public.reserve_on_order
UNION ALL SELECT 'order_on_rent', COUNT(*) FROM public.order_on_rent
ORDER BY table_name;

-- =====================================================================
-- 3/15: Task9-App_accounts.sql
-- Source blob: 3c965a53a03d09c83e73ae8fcfbaa2fc33ad5883
-- =====================================================================
-- Дополнение физической модели. Выполнить после Task3 и Task6.
-- BEGIN is managed by Deploy_HockeyCentre.sql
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
-- COMMIT is managed by Deploy_HockeyCentre.sql
-- Назначение ролей выполняется только доверенным администратором БД.
-- Не предоставлять пользователю приложения право UPDATE столбца role.

-- =====================================================================
-- 4/15: Task10-App_orders.sql
-- Source blob: 9e15ff5af2cc3d0b4b702985ceab5e21372ea170
-- =====================================================================
-- Выполнить после Task9. Исходные 12 таблиц и учебные строки не удаляются.
-- BEGIN is managed by Deploy_HockeyCentre.sql
CREATE TABLE IF NOT EXISTS public.hockey_zone_tariff (
 zone smallint PRIMARY KEY CHECK(zone IN (1,2)),
 id_service integer NOT NULL UNIQUE REFERENCES public.service(id_service),
 price numeric(12,2) NOT NULL CHECK(price >= 0)
);
-- Учебный тариф, НЕ фактическая цена центра. Администратор БД уточняет перед эксплуатацией.
INSERT INTO public.hockey_zone_tariff(zone,id_service,price)
SELECT z.number, min(s.id_service), 1000 FROM public.training_zone z
JOIN public.service s USING(id_training_zone) WHERE z.number IN (1,2)
GROUP BY z.number ON CONFLICT(zone) DO NOTHING;
DO $$ BEGIN IF (SELECT count(*) FROM public.hockey_zone_tariff) <> 2 THEN
 RAISE EXCEPTION 'Настройте две зоны и услуги перед использованием приложения';
END IF; END $$;
CREATE TABLE IF NOT EXISTS public.hockey_booking (
 id_booking uuid PRIMARY KEY,
 id_account bigint NOT NULL REFERENCES public.hockey_account(id_account),
 booking_date date NOT NULL,
 slot integer NOT NULL CHECK(slot BETWEEN 0 AND 10),
 tenant varchar(80) NOT NULL CHECK(btrim(tenant) <> ''),
 status varchar(30) NOT NULL DEFAULT 'Новый' CHECK(status IN ('Новый','Подтверждён','Отменён','Получен')),
 created_utc timestamptz NOT NULL DEFAULT now()
);
CREATE TABLE IF NOT EXISTS public.hockey_booking_zone (
 id_booking uuid NOT NULL REFERENCES public.hockey_booking(id_booking) ON DELETE RESTRICT,
 zone smallint NOT NULL REFERENCES public.hockey_zone_tariff(zone),
 booking_date date NOT NULL,
 slot integer NOT NULL CHECK(slot BETWEEN 0 AND 10),
 active boolean NOT NULL DEFAULT true,
 id_order_on_rent integer NOT NULL UNIQUE REFERENCES public.order_on_rent(id_order_on_rent),
 PRIMARY KEY(id_booking,zone)
);
CREATE UNIQUE INDEX IF NOT EXISTS hockey_booking_zone_active_uq
 ON public.hockey_booking_zone(booking_date,slot,zone) WHERE active;
CREATE INDEX IF NOT EXISTS hockey_booking_account_idx ON public.hockey_booking(id_account);
CREATE OR REPLACE FUNCTION public.hockey_save_profile(p_account bigint,p_last text,p_name text,p_middle text)
RETURNS void LANGUAGE plpgsql AS $$
DECLARE h integer;
BEGIN
 IF length(btrim(p_last)) NOT BETWEEN 1 AND 100 OR length(btrim(p_name)) NOT BETWEEN 1 AND 100 OR length(p_middle)>100 THEN
 RAISE EXCEPTION 'Введите фамилию и имя (до 100 символов)' USING ERRCODE='P0001'; END IF;
 SELECT id_human INTO h FROM public.hockey_account WHERE id_account=p_account FOR UPDATE;
 IF NOT FOUND THEN RAISE EXCEPTION 'Учётная запись не найдена'; END IF;
 IF h IS NULL THEN
 INSERT INTO public.human(last_name,name,middle_name) VALUES(btrim(p_last),btrim(p_name),nullif(btrim(p_middle),'')) RETURNING id_human INTO h;
 UPDATE public.hockey_account SET id_human=h WHERE id_account=p_account;
 ELSE
 UPDATE public.human SET last_name=btrim(p_last),name=btrim(p_name),middle_name=nullif(btrim(p_middle),'') WHERE id_human=h;
 END IF;
END $$;
CREATE OR REPLACE FUNCTION public.hockey_create_booking(p_id uuid,p_account bigint,p_date date,p_slot integer,p_zones integer,p_tenant text)
RETURNS void LANGUAGE plpgsql AS $$
DECLARE h integer; r text; t record; st timestamp; en timestamp; sess integer; a integer; reserve_id integer; o integer;
BEGIN
 SELECT id_human,role INTO h,r FROM public.hockey_account WHERE id_account=p_account FOR SHARE;
 IF NOT FOUND OR r NOT IN ('user','manager','administrator') THEN RAISE EXCEPTION 'Войдите в систему'; END IF;
 IF h IS NULL THEN RAISE EXCEPTION 'Сначала заполните фамилию и имя в профиле'; END IF;
 IF p_slot NOT BETWEEN 0 AND 10 OR p_zones NOT BETWEEN 1 AND 3 OR length(btrim(p_tenant)) NOT BETWEEN 1 AND 80 THEN RAISE EXCEPTION 'Проверьте время, зоны и арендатора'; END IF;
 st:=p_date+time '08:00'+p_slot*interval '70 minutes'; en:=st+interval '60 minutes';
 IF st <= (now() AT TIME ZONE 'Asia/Yekaterinburg') THEN RAISE EXCEPTION 'Сеанс уже начался'; END IF;
 INSERT INTO public.hockey_booking(id_booking,id_account,booking_date,slot,tenant) VALUES(p_id,p_account,p_date,p_slot,btrim(p_tenant));
 FOR t IN SELECT * FROM public.hockey_zone_tariff WHERE (p_zones & zone)<>0 ORDER BY zone LOOP
 -- Блокируем пересекающиеся сеансы исходной модели, включая старые заказы.
 PERFORM pg_advisory_xact_lock(74101,t.id_service);
 IF EXISTS(SELECT 1 FROM public.order_on_rent o2 JOIN public.rent_session s ON s.id_rent_session=o2.id_rent_session JOIN public.accept ac ON ac.id_accept=o2.id_accept
 WHERE s.id_service=t.id_service AND s.start_time<en AND s.end_time>st AND ac.condition<>'Отменён') THEN
 RAISE EXCEPTION 'Одна из зон уже занята' USING ERRCODE='P0001'; END IF;
 INSERT INTO public.rent_session(id_service,price,start_time,end_time) VALUES(t.id_service,t.price,st,en) RETURNING id_rent_session INTO sess;
 INSERT INTO public.accept(condition) VALUES('Новый') RETURNING id_accept INTO a;
 INSERT INTO public.reserve_on_order(price) VALUES(t.price) RETURNING id_reserve_on_order INTO reserve_id;
 INSERT INTO public.order_on_rent(id_human,id_accept,id_reserve_on_order,id_rent_session) VALUES(h,a,reserve_id,sess) RETURNING id_order_on_rent INTO o;
 INSERT INTO public.hockey_booking_zone(id_booking,zone,booking_date,slot,id_order_on_rent) VALUES(p_id,t.zone,p_date,p_slot,o);
 END LOOP;
END $$;
CREATE OR REPLACE FUNCTION public.hockey_change_booking(p_account bigint,p_id uuid,p_action text,p_tenant text DEFAULT NULL,p_price numeric DEFAULT NULL)
RETURNS void LANGUAGE plpgsql AS $$
DECLARE b public.hockey_booking%ROWTYPE; r text; next_status text; z record;
BEGIN
 SELECT role INTO r FROM public.hockey_account WHERE id_account=p_account FOR SHARE;
 SELECT * INTO b FROM public.hockey_booking WHERE id_booking=p_id FOR UPDATE;
 IF NOT FOUND OR r IS NULL OR (r='user' AND b.id_account<>p_account) THEN RAISE EXCEPTION 'Нет доступа к заказу'; END IF;
 next_status:=b.status;
 CASE p_action
 WHEN 'confirm' THEN
 IF r NOT IN ('manager','administrator') OR b.status<>'Новый' THEN RAISE EXCEPTION 'Подтверждение недоступно'; END IF;
 next_status:='Подтверждён';
 WHEN 'cancel' THEN
 IF b.status NOT IN ('Новый','Подтверждён') OR b.booking_date+time '08:00'+b.slot*interval '70 minutes' <= now() AT TIME ZONE 'Asia/Yekaterinburg' THEN RAISE EXCEPTION 'Отмена недоступна'; END IF;
 next_status:='Отменён';
 WHEN 'receive' THEN
 IF b.id_account<>p_account OR b.status<>'Подтверждён' OR b.booking_date+time '08:00'+b.slot*interval '70 minutes'+interval '60 minutes' > now() AT TIME ZONE 'Asia/Yekaterinburg' THEN RAISE EXCEPTION 'Получение доступно владельцу после завершения подтверждённого сеанса'; END IF;
 next_status:='Получен';
 WHEN 'edit' THEN
 IF (r<>'administrator' AND NOT(b.id_account=p_account AND b.status='Новый')) OR b.status NOT IN ('Новый','Подтверждён') OR length(btrim(coalesce(p_tenant,''))) NOT BETWEEN 1 AND 80 THEN RAISE EXCEPTION 'Изменение недоступно или неверный арендатор'; END IF;
 IF p_price IS NOT NULL AND (r<>'administrator' OR p_price<0 OR p_price>9999999999.99) THEN RAISE EXCEPTION 'Недопустимая цена'; END IF;
 UPDATE public.hockey_booking SET tenant=btrim(p_tenant) WHERE id_booking=p_id;
 IF p_price IS NOT NULL THEN
 UPDATE public.reserve_on_order ro SET price=p_price FROM public.order_on_rent o JOIN public.hockey_booking_zone bz USING(id_order_on_rent) WHERE bz.id_booking=p_id AND ro.id_reserve_on_order=o.id_reserve_on_order;
 END IF;
 WHEN 'delete' THEN
 IF r<>'administrator' OR b.status<>'Отменён' THEN RAISE EXCEPTION 'Удаление доступно администратору только для отменённых заказов'; END IF;
 FOR z IN SELECT o.* FROM public.order_on_rent o JOIN public.hockey_booking_zone bz USING(id_order_on_rent) WHERE bz.id_booking=p_id LOOP
 DELETE FROM public.hockey_booking_zone WHERE id_order_on_rent=z.id_order_on_rent;
 DELETE FROM public.order_on_rent WHERE id_order_on_rent=z.id_order_on_rent;
 DELETE FROM public.accept WHERE id_accept=z.id_accept;
 DELETE FROM public.reserve_on_order WHERE id_reserve_on_order=z.id_reserve_on_order;
 DELETE FROM public.rent_session WHERE id_rent_session=z.id_rent_session AND NOT EXISTS(SELECT 1 FROM public.order_on_rent WHERE id_rent_session=z.id_rent_session);
 END LOOP;
 DELETE FROM public.hockey_booking WHERE id_booking=p_id; RETURN;
 ELSE RAISE EXCEPTION 'Неизвестная операция';
 END CASE;
 UPDATE public.hockey_booking SET status=next_status WHERE id_booking=p_id;
 UPDATE public.hockey_booking_zone SET active=(next_status<>'Отменён') WHERE id_booking=p_id;
 UPDATE public.accept ac SET condition=next_status FROM public.order_on_rent o JOIN public.hockey_booking_zone bz USING(id_order_on_rent) WHERE bz.id_booking=p_id AND ac.id_accept=o.id_accept;
END $$;
-- COMMIT is managed by Deploy_HockeyCentre.sql

-- =====================================================================
-- 5/15: Task11-App_integrity.sql
-- Source blob: 78bab06c9d44fcb72119e4df518aa50db36f4447
-- =====================================================================
-- Выполнить после Task10. Дополнительные проверки и администрирование.
-- BEGIN is managed by Deploy_HockeyCentre.sql
-- Согласованность денормализованной даты/слота с родительским заказом.
DO $$ BEGIN
 IF NOT EXISTS(SELECT 1 FROM pg_constraint WHERE conrelid='public.hockey_booking'::regclass AND conname='hockey_booking_date_slot_uq') THEN
 ALTER TABLE public.hockey_booking ADD CONSTRAINT hockey_booking_date_slot_uq UNIQUE(id_booking,booking_date,slot);
 END IF;
 IF NOT EXISTS(SELECT 1 FROM pg_constraint WHERE conrelid='public.hockey_booking_zone'::regclass AND conname='hockey_booking_zone_parent_fk') THEN
 ALTER TABLE public.hockey_booking_zone ADD CONSTRAINT hockey_booking_zone_parent_fk FOREIGN KEY(id_booking,booking_date,slot) REFERENCES public.hockey_booking(id_booking,booking_date,slot) ON UPDATE CASCADE;
 END IF;
END $$;
CREATE OR REPLACE FUNCTION public.hockey_set_role(p_actor bigint,p_target bigint,p_role text)
RETURNS void LANGUAGE plpgsql AS $$
BEGIN
 -- Сериализуем изменения ролей, не позволяем менять собственную роль.
 PERFORM pg_advisory_xact_lock(74102,1);
 IF NOT EXISTS(SELECT 1 FROM public.hockey_account WHERE id_account=p_actor AND role='administrator') OR p_actor=p_target OR p_role NOT IN ('user','manager','administrator') THEN
 RAISE EXCEPTION 'Изменение роли недоступно'; END IF;
 UPDATE public.hockey_account SET role=p_role WHERE id_account=p_target;
 IF NOT FOUND THEN RAISE EXCEPTION 'Учётная запись не найдена'; END IF;
END $$;
-- Единое представление для отчётов, основанное на исходных таблицах.
CREATE OR REPLACE VIEW public.hockey_order_report AS
 SELECT b.id_booking,b.id_account,b.booking_date,b.slot,sum(z.zone)::int AS zones,b.tenant,b.status,
 sum(ro.price) AS price,a.login
 FROM public.hockey_booking b JOIN public.hockey_booking_zone z USING(id_booking)
 JOIN public.order_on_rent o USING(id_order_on_rent)
 JOIN public.reserve_on_order ro USING(id_reserve_on_order)
 JOIN public.hockey_account a ON a.id_account=b.id_account
 GROUP BY b.id_booking,a.login;
-- COMMIT is managed by Deploy_HockeyCentre.sql

-- =====================================================================
-- 6/15: Task13-Runtime_grants.sql
-- Source blob: a120b715dfb9ab3975a28a837b91c4f25600ba52
-- =====================================================================
-- Выполняет доверенный владелец объектов БД / администратор PostgreSQL.
-- Групповая роль без LOGIN; отдельную LOGIN-роль включить в неё вручную.
-- BEGIN is managed by Deploy_HockeyCentre.sql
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
-- COMMIT is managed by Deploy_HockeyCentre.sql
-- Учебное ограничение: actor ID передаётся доверенным клиентом, не является серверным токеном.

-- =====================================================================
-- 7/15: Task14-Staff_roles.sql
-- Source blob: 58ec20024ecfbba6a32660c42b7f931066dc97d4
-- =====================================================================
-- Task14: после Task13. Выполнять владельцем БД. Не изменяет существующие данные.
-- BEGIN is managed by Deploy_HockeyCentre.sql
CREATE OR REPLACE FUNCTION public.hockey_create_booking(p_id uuid,p_account bigint,p_date date,p_slot integer,p_zones integer,p_tenant text)
RETURNS void LANGUAGE plpgsql SECURITY DEFINER SET search_path TO pg_catalog,pg_temp AS $$
DECLARE h integer; r text; t record; st timestamp; en timestamp; sess integer; a integer; reserve_id integer; o integer;
BEGIN
 SELECT id_human,role INTO h,r FROM public.hockey_account WHERE id_account=p_account FOR SHARE;
 IF NOT FOUND OR r <> 'user' THEN RAISE EXCEPTION 'Войдите в систему'; END IF;
 IF h IS NULL THEN RAISE EXCEPTION 'Сначала заполните фамилию и имя в профиле'; END IF;
 IF p_slot NOT BETWEEN 0 AND 10 OR p_zones NOT BETWEEN 1 AND 3 OR length(btrim(p_tenant)) NOT BETWEEN 1 AND 80 THEN RAISE EXCEPTION 'Проверьте время, зоны и арендатора'; END IF;
 st:=p_date+time '08:00'+p_slot*interval '70 minutes'; en:=st+interval '60 minutes';
 IF st <= (now() AT TIME ZONE 'Asia/Yekaterinburg') THEN RAISE EXCEPTION 'Сеанс уже начался'; END IF;
 INSERT INTO public.hockey_booking(id_booking,id_account,booking_date,slot,tenant) VALUES(p_id,p_account,p_date,p_slot,btrim(p_tenant));
 FOR t IN SELECT * FROM public.hockey_zone_tariff WHERE (p_zones & zone)<>0 ORDER BY zone LOOP
 -- Блокируем пересекающиеся сеансы исходной модели, включая старые заказы.
 PERFORM pg_advisory_xact_lock(74101,t.id_service);
 IF EXISTS(SELECT 1 FROM public.order_on_rent o2 JOIN public.rent_session s ON s.id_rent_session=o2.id_rent_session JOIN public.accept ac ON ac.id_accept=o2.id_accept
 WHERE s.id_service=t.id_service AND s.start_time<en AND s.end_time>st AND ac.condition<>'Отменён') THEN
 RAISE EXCEPTION 'Одна из зон уже занята' USING ERRCODE='P0001'; END IF;
 INSERT INTO public.rent_session(id_service,price,start_time,end_time) VALUES(t.id_service,t.price,st,en) RETURNING id_rent_session INTO sess;
 INSERT INTO public.accept(condition) VALUES('Новый') RETURNING id_accept INTO a;
 INSERT INTO public.reserve_on_order(price) VALUES(t.price) RETURNING id_reserve_on_order INTO reserve_id;
 INSERT INTO public.order_on_rent(id_human,id_accept,id_reserve_on_order,id_rent_session) VALUES(h,a,reserve_id,sess) RETURNING id_order_on_rent INTO o;
 INSERT INTO public.hockey_booking_zone(id_booking,zone,booking_date,slot,id_order_on_rent) VALUES(p_id,t.zone,p_date,p_slot,o);
 END LOOP;
END $$;

CREATE OR REPLACE FUNCTION public.hockey_change_booking(p_account bigint,p_id uuid,p_action text,p_tenant text DEFAULT NULL,p_price numeric DEFAULT NULL)
RETURNS void LANGUAGE plpgsql SECURITY DEFINER SET search_path TO pg_catalog,pg_temp AS $$
DECLARE b public.hockey_booking%ROWTYPE; r text; next_status text; z record;
BEGIN
 SELECT role INTO r FROM public.hockey_account WHERE id_account=p_account AND id_human IS NOT NULL FOR SHARE;
 SELECT * INTO b FROM public.hockey_booking WHERE id_booking=p_id FOR UPDATE;
 IF NOT FOUND OR r IS NULL OR (r='user' AND b.id_account<>p_account) THEN RAISE EXCEPTION 'Нет доступа к заказу'; END IF;
 IF (r='user' AND p_action NOT IN ('edit','cancel','receive')) OR
    (r='manager' AND p_action NOT IN ('confirm','cancel')) OR
    (r='administrator' AND p_action NOT IN ('edit','cancel','delete')) OR
    (r<>'administrator' AND p_price IS NOT NULL) THEN RAISE EXCEPTION 'Недостаточно прав для операции'; END IF;
 next_status:=b.status;
 CASE p_action
 WHEN 'confirm' THEN
 IF r<>'manager' OR b.status<>'Новый' OR b.booking_date+time '08:00'+b.slot*interval '70 minutes' <= now() AT TIME ZONE 'Asia/Yekaterinburg' THEN RAISE EXCEPTION 'Подтверждение недоступно'; END IF;
 next_status:='Подтверждён';
 WHEN 'cancel' THEN
 IF b.status NOT IN ('Новый','Подтверждён') OR b.booking_date+time '08:00'+b.slot*interval '70 minutes' <= now() AT TIME ZONE 'Asia/Yekaterinburg' THEN RAISE EXCEPTION 'Отмена недоступна'; END IF;
 next_status:='Отменён';
 WHEN 'receive' THEN
 IF b.id_account<>p_account OR b.status<>'Подтверждён' OR b.booking_date+time '08:00'+b.slot*interval '70 minutes'+interval '60 minutes' > now() AT TIME ZONE 'Asia/Yekaterinburg' THEN RAISE EXCEPTION 'Получение доступно владельцу после завершения подтверждённого сеанса'; END IF;
 next_status:='Получен';
 WHEN 'edit' THEN
 IF (r<>'administrator' AND NOT(b.id_account=p_account AND b.status='Новый')) OR b.status NOT IN ('Новый','Подтверждён') OR length(btrim(coalesce(p_tenant,''))) NOT BETWEEN 1 AND 80 THEN RAISE EXCEPTION 'Изменение недоступно или неверный арендатор'; END IF;
 IF p_price IS NOT NULL AND (r<>'administrator' OR p_price<0 OR p_price>9999999999.99) THEN RAISE EXCEPTION 'Недопустимая цена'; END IF;
 UPDATE public.hockey_booking SET tenant=btrim(p_tenant) WHERE id_booking=p_id;
 IF p_price IS NOT NULL THEN
 UPDATE public.reserve_on_order ro SET price=p_price FROM public.order_on_rent o JOIN public.hockey_booking_zone bz USING(id_order_on_rent) WHERE bz.id_booking=p_id AND ro.id_reserve_on_order=o.id_reserve_on_order;
 END IF;
 WHEN 'delete' THEN
 IF r<>'administrator' OR b.status<>'Отменён' THEN RAISE EXCEPTION 'Удаление доступно администратору только для отменённых заказов'; END IF;
 FOR z IN SELECT o.* FROM public.order_on_rent o JOIN public.hockey_booking_zone bz USING(id_order_on_rent) WHERE bz.id_booking=p_id LOOP
 DELETE FROM public.hockey_booking_zone WHERE id_order_on_rent=z.id_order_on_rent;
 DELETE FROM public.order_on_rent WHERE id_order_on_rent=z.id_order_on_rent;
 DELETE FROM public.accept WHERE id_accept=z.id_accept;
 DELETE FROM public.reserve_on_order WHERE id_reserve_on_order=z.id_reserve_on_order;
 DELETE FROM public.rent_session WHERE id_rent_session=z.id_rent_session AND NOT EXISTS(SELECT 1 FROM public.order_on_rent WHERE id_rent_session=z.id_rent_session);
 END LOOP;
 DELETE FROM public.hockey_booking WHERE id_booking=p_id; RETURN;
 ELSE RAISE EXCEPTION 'Неизвестная операция';
 END CASE;
 UPDATE public.hockey_booking SET status=next_status WHERE id_booking=p_id;
 UPDATE public.hockey_booking_zone SET active=(next_status<>'Отменён') WHERE id_booking=p_id;
 UPDATE public.accept ac SET condition=next_status FROM public.order_on_rent o JOIN public.hockey_booking_zone bz USING(id_order_on_rent) WHERE bz.id_booking=p_id AND ac.id_accept=o.id_accept;
END $$;

-- Старый интерфейс назначения ролей больше недоступен даже через функцию.
CREATE OR REPLACE FUNCTION public.hockey_set_role(p_actor bigint,p_target bigint,p_role text)
RETURNS void LANGUAGE plpgsql SECURITY INVOKER SET search_path TO pg_catalog,pg_temp AS $$
BEGIN
 RAISE EXCEPTION 'Роли назначает только системный администратор через PostgreSQL';
END $$;
REVOKE ALL ON FUNCTION public.hockey_set_role(bigint,bigint,text) FROM PUBLIC,hockey_runtime;
REVOKE ALL ON FUNCTION public.hockey_create_booking(uuid,bigint,date,integer,integer,text),public.hockey_change_booking(bigint,uuid,text,text,numeric) FROM PUBLIC;
GRANT EXECUTE ON FUNCTION public.hockey_create_booking(uuid,bigint,date,integer,integer,text),public.hockey_change_booking(bigint,uuid,text,text,numeric) TO hockey_runtime;
-- COMMIT is managed by Deploy_HockeyCentre.sql

-- =====================================================================
-- 8/15: Task15-Input_validation.sql
-- Source blob: d5d684fafa073efa9194ceb07d2077853f09cf00
-- =====================================================================
-- Task15: обязательные поля и домены. После Task14, от владельца БД.
-- Существующие данные не изменяются; функции сохраняют права и политику ролей.
-- BEGIN is managed by Deploy_HockeyCentre.sql
CREATE OR REPLACE FUNCTION public.hockey_save_profile(p_account bigint,p_last text,p_name text,p_middle text)
RETURNS void LANGUAGE plpgsql SECURITY DEFINER SET search_path TO pg_catalog,pg_temp AS $$
DECLARE h integer;
BEGIN
 IF p_last IS NULL OR p_name IS NULL OR p_last !~ '[^[:space:]]' OR p_name !~ '[^[:space:]]'
 OR length(btrim(p_last)) NOT BETWEEN 1 AND 100 OR length(btrim(p_name)) NOT BETWEEN 1 AND 100
 OR length(btrim(coalesce(p_middle,'')))>100 OR p_last ~ '[[:cntrl:]]' OR p_name ~ '[[:cntrl:]]' OR coalesce(p_middle,'') ~ '[[:cntrl:]]' THEN
 RAISE EXCEPTION 'Введите фамилию и имя (до 100 символов)' USING ERRCODE='P0001'; END IF;
 SELECT id_human INTO h FROM public.hockey_account WHERE id_account=p_account FOR UPDATE;
 IF NOT FOUND THEN RAISE EXCEPTION 'Учётная запись не найдена'; END IF;
 IF h IS NULL THEN
 INSERT INTO public.human(last_name,name,middle_name) VALUES(btrim(p_last),btrim(p_name),nullif(btrim(coalesce(p_middle,'')),'')) RETURNING id_human INTO h;
 UPDATE public.hockey_account SET id_human=h WHERE id_account=p_account;
 ELSE
 UPDATE public.human SET last_name=btrim(p_last),name=btrim(p_name),middle_name=nullif(btrim(coalesce(p_middle,'')),'') WHERE id_human=h;
 END IF;
END $$;
CREATE OR REPLACE FUNCTION public.hockey_create_booking(p_id uuid,p_account bigint,p_date date,p_slot integer,p_zones integer,p_tenant text)
RETURNS void LANGUAGE plpgsql SECURITY DEFINER SET search_path TO pg_catalog,pg_temp AS $$
DECLARE h integer; r text; t record; st timestamp; en timestamp; sess integer; a integer; reserve_id integer; o integer;
BEGIN
 SELECT id_human,role INTO h,r FROM public.hockey_account WHERE id_account=p_account FOR SHARE;
 IF NOT FOUND OR r <> 'user' THEN RAISE EXCEPTION 'Войдите в систему'; END IF;
 IF h IS NULL THEN RAISE EXCEPTION 'Сначала заполните фамилию и имя в профиле'; END IF;
 IF p_id IS NULL OR p_date IS NULL OR NOT isfinite(p_date) OR p_date NOT BETWEEN date '0001-01-01' AND date '9999-12-31'
 OR p_slot IS NULL OR p_slot NOT BETWEEN 0 AND 10 OR p_zones IS NULL OR p_zones NOT BETWEEN 1 AND 3
 OR p_tenant IS NULL OR p_tenant !~ '[^[:space:]]' OR p_tenant ~ '[[:cntrl:]]' OR length(btrim(p_tenant)) NOT BETWEEN 1 AND 80
 THEN RAISE EXCEPTION 'Проверьте дату, время, зоны и арендатора'; END IF;
 -- Блокируем выбранные тарифы до конца транзакции; проверяем полноту набора.
 PERFORM 1 FROM public.hockey_zone_tariff WHERE (p_zones & zone)<>0 ORDER BY zone FOR SHARE;
 IF (SELECT count(*) FROM public.hockey_zone_tariff WHERE (p_zones & zone)<>0) <> (CASE WHEN p_zones=3 THEN 2 ELSE 1 END)
 THEN RAISE EXCEPTION 'Не настроен тариф выбранной зоны'; END IF;
 IF EXISTS(SELECT 1 FROM public.hockey_zone_tariff WHERE (p_zones & zone)<>0 AND price='NaN'::numeric)
 THEN RAISE EXCEPTION 'Некорректный тариф зоны'; END IF;
 st:=p_date+time '08:00'+p_slot*interval '70 minutes'; en:=st+interval '60 minutes';
 IF st <= (now() AT TIME ZONE 'Asia/Yekaterinburg') THEN RAISE EXCEPTION 'Сеанс уже начался'; END IF;
 INSERT INTO public.hockey_booking(id_booking,id_account,booking_date,slot,tenant) VALUES(p_id,p_account,p_date,p_slot,btrim(p_tenant));
 FOR t IN SELECT * FROM public.hockey_zone_tariff WHERE (p_zones & zone)<>0 ORDER BY zone LOOP
 -- Блокируем пересекающиеся сеансы исходной модели, включая старые заказы.
 PERFORM pg_advisory_xact_lock(74101,t.id_service);
 IF EXISTS(SELECT 1 FROM public.order_on_rent o2 JOIN public.rent_session s ON s.id_rent_session=o2.id_rent_session JOIN public.accept ac ON ac.id_accept=o2.id_accept
 WHERE s.id_service=t.id_service AND s.start_time<en AND s.end_time>st AND ac.condition<>'Отменён') THEN
 RAISE EXCEPTION 'Одна из зон уже занята' USING ERRCODE='P0001'; END IF;
 INSERT INTO public.rent_session(id_service,price,start_time,end_time) VALUES(t.id_service,t.price,st,en) RETURNING id_rent_session INTO sess;
 INSERT INTO public.accept(condition) VALUES('Новый') RETURNING id_accept INTO a;
 INSERT INTO public.reserve_on_order(price) VALUES(t.price) RETURNING id_reserve_on_order INTO reserve_id;
 INSERT INTO public.order_on_rent(id_human,id_accept,id_reserve_on_order,id_rent_session) VALUES(h,a,reserve_id,sess) RETURNING id_order_on_rent INTO o;
 INSERT INTO public.hockey_booking_zone(id_booking,zone,booking_date,slot,id_order_on_rent) VALUES(p_id,t.zone,p_date,p_slot,o);
 END LOOP;
END $$;

CREATE OR REPLACE FUNCTION public.hockey_change_booking(p_account bigint,p_id uuid,p_action text,p_tenant text DEFAULT NULL,p_price numeric DEFAULT NULL)
RETURNS void LANGUAGE plpgsql SECURITY DEFINER SET search_path TO pg_catalog,pg_temp AS $$
DECLARE b public.hockey_booking%ROWTYPE; r text; next_status text; z record;
BEGIN
 SELECT role INTO r FROM public.hockey_account WHERE id_account=p_account AND id_human IS NOT NULL FOR SHARE;
 SELECT * INTO b FROM public.hockey_booking WHERE id_booking=p_id FOR UPDATE;
 IF NOT FOUND OR r IS NULL OR (r='user' AND b.id_account<>p_account) THEN RAISE EXCEPTION 'Нет доступа к заказу'; END IF;
 IF (r='user' AND p_action NOT IN ('edit','cancel','receive')) OR
    (r='manager' AND p_action NOT IN ('confirm','cancel')) OR
    (r='administrator' AND p_action NOT IN ('edit','cancel','delete')) OR
    (r<>'administrator' AND p_price IS NOT NULL) THEN RAISE EXCEPTION 'Недостаточно прав для операции'; END IF;
 next_status:=b.status;
 CASE p_action
 WHEN 'confirm' THEN
 IF r<>'manager' OR b.status<>'Новый' OR b.booking_date+time '08:00'+b.slot*interval '70 minutes' <= now() AT TIME ZONE 'Asia/Yekaterinburg' THEN RAISE EXCEPTION 'Подтверждение недоступно'; END IF;
 next_status:='Подтверждён';
 WHEN 'cancel' THEN
 IF b.status NOT IN ('Новый','Подтверждён') OR b.booking_date+time '08:00'+b.slot*interval '70 minutes' <= now() AT TIME ZONE 'Asia/Yekaterinburg' THEN RAISE EXCEPTION 'Отмена недоступна'; END IF;
 next_status:='Отменён';
 WHEN 'receive' THEN
 IF b.id_account<>p_account OR b.status<>'Подтверждён' OR b.booking_date+time '08:00'+b.slot*interval '70 minutes'+interval '60 minutes' > now() AT TIME ZONE 'Asia/Yekaterinburg' THEN RAISE EXCEPTION 'Получение доступно владельцу после завершения подтверждённого сеанса'; END IF;
 next_status:='Получен';
 WHEN 'edit' THEN
 IF (r<>'administrator' AND NOT(b.id_account=p_account AND b.status='Новый')) OR b.status NOT IN ('Новый','Подтверждён') OR length(btrim(coalesce(p_tenant,''))) NOT BETWEEN 1 AND 80 OR p_tenant !~ '[^[:space:]]' OR p_tenant ~ '[[:cntrl:]]' THEN RAISE EXCEPTION 'Изменение недоступно или неверный арендатор'; END IF;
 IF p_price IS NOT NULL AND (r<>'administrator' OR p_price<0 OR p_price>9999999999.99 OR p_price='NaN'::numeric OR round(p_price,2)<>p_price) THEN RAISE EXCEPTION 'Недопустимая цена'; END IF;
 UPDATE public.hockey_booking SET tenant=btrim(p_tenant) WHERE id_booking=p_id;
 IF p_price IS NOT NULL THEN
 UPDATE public.reserve_on_order ro SET price=p_price FROM public.order_on_rent o JOIN public.hockey_booking_zone bz USING(id_order_on_rent) WHERE bz.id_booking=p_id AND ro.id_reserve_on_order=o.id_reserve_on_order;
 END IF;
 WHEN 'delete' THEN
 IF r<>'administrator' OR b.status<>'Отменён' THEN RAISE EXCEPTION 'Удаление доступно администратору только для отменённых заказов'; END IF;
 FOR z IN SELECT o.* FROM public.order_on_rent o JOIN public.hockey_booking_zone bz USING(id_order_on_rent) WHERE bz.id_booking=p_id LOOP
 DELETE FROM public.hockey_booking_zone WHERE id_order_on_rent=z.id_order_on_rent;
 DELETE FROM public.order_on_rent WHERE id_order_on_rent=z.id_order_on_rent;
 DELETE FROM public.accept WHERE id_accept=z.id_accept;
 DELETE FROM public.reserve_on_order WHERE id_reserve_on_order=z.id_reserve_on_order;
 DELETE FROM public.rent_session WHERE id_rent_session=z.id_rent_session AND NOT EXISTS(SELECT 1 FROM public.order_on_rent WHERE id_rent_session=z.id_rent_session);
 END LOOP;
 DELETE FROM public.hockey_booking WHERE id_booking=p_id; RETURN;
 ELSE RAISE EXCEPTION 'Неизвестная операция';
 END CASE;
 UPDATE public.hockey_booking SET status=next_status WHERE id_booking=p_id;
 UPDATE public.hockey_booking_zone SET active=(next_status<>'Отменён') WHERE id_booking=p_id;
 UPDATE public.accept ac SET condition=next_status FROM public.order_on_rent o JOIN public.hockey_booking_zone bz USING(id_order_on_rent) WHERE bz.id_booking=p_id AND ac.id_accept=o.id_accept;
END $$;


REVOKE ALL ON FUNCTION public.hockey_save_profile(bigint,text,text,text),public.hockey_create_booking(uuid,bigint,date,integer,integer,text),public.hockey_change_booking(bigint,uuid,text,text,numeric) FROM PUBLIC;
GRANT EXECUTE ON FUNCTION public.hockey_save_profile(bigint,text,text,text),public.hockey_create_booking(uuid,bigint,date,integer,integer,text),public.hockey_change_booking(bigint,uuid,text,text,numeric) TO hockey_runtime;
-- COMMIT is managed by Deploy_HockeyCentre.sql

-- =====================================================================
-- 9/15: Task17-Performance_indexes.sql
-- Source blob: 7eaf81e31484d48c0c2bd5ce351bfc6830e2076b
-- =====================================================================
-- Task17: оптимизация существующих путей выборки. PostgreSQL 18.
-- Выполнять владельцем БД в период без активных записей.
-- BEGIN is managed by Deploy_HockeyCentre.sql
CREATE INDEX IF NOT EXISTS hockey_booking_owner_date_slot_idx
 ON public.hockey_booking(id_account,booking_date,slot);
CREATE INDEX IF NOT EXISTS hockey_booking_date_slot_idx
 ON public.hockey_booking(booking_date,slot);
CREATE INDEX IF NOT EXISTS rent_session_service_start_end_idx
 ON public.rent_session(id_service,start_time,end_time);
CREATE INDEX IF NOT EXISTS order_on_rent_session_idx
 ON public.order_on_rent(id_rent_session);
-- Поддержка связей исходной модели, используемых при поиске пересечений и удалении.
ANALYZE public.hockey_booking;
ANALYZE public.hockey_booking_zone;
ANALYZE public.rent_session;
ANALYZE public.order_on_rent;
-- COMMIT is managed by Deploy_HockeyCentre.sql
-- Фактический выбор плана зависит от статистики и количества строк.
-- Никаких изменений существующих данных, прав, ограничений или настроек сервера.

-- =====================================================================
-- 10/15: Task19-Device_sessions.sql
-- Source blob: 8540b7b618e3b9e133e9e53ff0567251831a1163
-- =====================================================================
-- Task19. Выполнять владельцем БД после Task15/Task17.
-- Существующие учётные записи и заказы не изменяются.
-- BEGIN is managed by Deploy_HockeyCentre.sql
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
-- COMMIT is managed by Deploy_HockeyCentre.sql
-- Токены действуют до выхода, отзыва или изменения учётных данных/роли.
-- Пароли, коды и исходные токены не хранятся в таблице сессий.

-- =====================================================================
-- 11/15: Task21-Profile_contact.sql
-- Source blob: 78938a0f9b2866168c9bd6394964db6548f28ce9
-- =====================================================================
-- Task21: contact phone, after Task19. Execute as owner of the database objects.
-- BEGIN is managed by Deploy_HockeyCentre.sql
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
-- COMMIT is managed by Deploy_HockeyCentre.sql
-- A phone is an optional unverified contact, not a credential. No uniqueness or OTP policy yet.

-- =====================================================================
-- 12/15: Task24-Password_change.sql
-- Source blob: 5420b708224d3893336092069364963fbcc7bcfc
-- =====================================================================
-- Task24: verified recovery contacts and atomic password/session change.
-- Execute as owner after Task19 and Task21. Trusted educational client only:
-- OTP verification must be moved to a server for public deployment.
-- BEGIN is managed by Deploy_HockeyCentre.sql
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
-- COMMIT is managed by Deploy_HockeyCentre.sql

-- =====================================================================
-- 13/15: Task26-Account_edit.sql
-- Source blob: 78b635cb698c37e487770309408481aab1d28dd9
-- =====================================================================
-- Task26. After Task19, Task21, Task24. Run as database owner.
-- BEGIN is managed by Deploy_HockeyCentre.sql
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
-- COMMIT is managed by Deploy_HockeyCentre.sql
-- OTP and password confirmation are currently enforced by the trusted local client.

-- =====================================================================
-- 14/15: Task27-Verified_contacts_and_orders.sql
-- Source blob: 5c35654652d7654467c495543144889ef668e963
-- =====================================================================
-- Task27: after Task26; execute as database owner.
-- BEGIN is managed by Deploy_HockeyCentre.sql
ALTER TABLE public.hockey_account ADD COLUMN IF NOT EXISTS email_verified_utc timestamptz;
CREATE OR REPLACE FUNCTION public.hockey_clear_email_verification()
RETURNS trigger LANGUAGE plpgsql SET search_path TO pg_catalog,pg_temp AS $$
BEGIN
 IF NEW.email IS DISTINCT FROM OLD.email THEN NEW.email_verified_utc:=NULL; END IF;
 RETURN NEW;
END $$;
DROP TRIGGER IF EXISTS hockey_clear_email_verification ON public.hockey_account;
CREATE TRIGGER hockey_clear_email_verification BEFORE UPDATE OF email ON public.hockey_account
 FOR EACH ROW EXECUTE FUNCTION public.hockey_clear_email_verification();
CREATE OR REPLACE FUNCTION public.hockey_mark_contact_verified(p_id bigint,p_device uuid,p_digest bytea,p_channel text,p_contact text)
RETURNS void LANGUAGE plpgsql SECURITY DEFINER SET search_path TO pg_catalog,pg_temp AS $$
DECLARE a public.hockey_account%ROWTYPE;
BEGIN
 SELECT * INTO a FROM public.hockey_account WHERE id_account=p_id FOR UPDATE;
 IF NOT FOUND OR NOT EXISTS(SELECT 1 FROM public.hockey_device_session s WHERE s.id_account=p_id AND s.device_id=p_device AND s.token_hash=p_digest)
 THEN RAISE EXCEPTION 'Сессия завершена. Войдите заново.'; END IF;
 IF p_contact IS NULL OR p_contact='' THEN RAISE EXCEPTION 'Контакт не указан'; END IF;
 IF p_channel='email' AND a.email=p_contact THEN
  UPDATE public.hockey_account SET email_verified_utc=coalesce(email_verified_utc,now()) WHERE id_account=p_id;
 ELSIF p_channel='sms' AND a.phone=p_contact THEN
  UPDATE public.hockey_account SET phone_verified_utc=coalesce(phone_verified_utc,now()) WHERE id_account=p_id;
 ELSE RAISE EXCEPTION 'Контакт изменился. Запросите новый код.'; END IF;
END $$;
CREATE OR REPLACE FUNCTION public.hockey_password_contacts(p_account bigint,p_device uuid,p_digest bytea)
RETURNS TABLE(email text,verified_phone text)
LANGUAGE sql STABLE SECURITY DEFINER SET search_path TO pg_catalog,pg_temp AS $$
 SELECT CASE WHEN a.email_verified_utc IS NOT NULL THEN a.email::text ELSE ''::text END,
 CASE WHEN a.phone_verified_utc IS NOT NULL THEN coalesce(a.phone,'')::text ELSE ''::text END
 FROM public.hockey_account a JOIN public.hockey_device_session s USING(id_account)
 WHERE a.id_account=p_account AND s.device_id=p_device AND s.token_hash=p_digest;
$$;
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
 IF p_email IS DISTINCT FROM p_oldemail THEN
  UPDATE public.hockey_account SET email_verified_utc=now() WHERE id_account=p_id;
 END IF;
 IF p_phone<>'' AND p_phone IS DISTINCT FROM p_oldphone THEN
  UPDATE public.hockey_account SET phone_verified_utc=now() WHERE id_account=p_id;
 END IF;
 DELETE FROM public.hockey_device_session WHERE id_account=p_id;
 INSERT INTO public.hockey_device_session(id_account,device_id,token_hash) VALUES(p_id,p_device,p_digest);
END $$;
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
  IF a.email_verified_utc IS NULL OR a.email IS DISTINCT FROM p_contact THEN RAISE EXCEPTION 'Контакт изменился. Запросите новый код.'; END IF;
 ELSIF p_channel='sms' THEN
  IF a.phone_verified_utc IS NULL OR a.phone IS DISTINCT FROM p_contact THEN RAISE EXCEPTION 'Номер не подтверждён или изменился.'; END IF;
 ELSE RAISE EXCEPTION 'Недопустимый канал подтверждения'; END IF;
 UPDATE public.hockey_account SET password_salt=p_salt,password_hash=p_hash,password_iterations=p_iterations WHERE id_account=p_account;
 -- Explicit deletion also covers a repeated hash; Task19 already invalidates on change.
 DELETE FROM public.hockey_device_session WHERE id_account=p_account;
 IF p_keep THEN INSERT INTO public.hockey_device_session(id_account,device_id,token_hash) VALUES(p_account,p_device,p_digest); END IF;
END $$;
CREATE OR REPLACE FUNCTION public.hockey_create_booking(p_id uuid,p_account bigint,p_date date,p_slot integer,p_zones integer,p_tenant text)
RETURNS void LANGUAGE plpgsql SECURITY DEFINER SET search_path TO pg_catalog,pg_temp AS $$
DECLARE h integer; r text; t record; st timestamp; en timestamp; sess integer; a integer; reserve_id integer; o integer; actual_tenant text;
BEGIN
 SELECT id_human,role INTO h,r FROM public.hockey_account WHERE id_account=p_account FOR SHARE;
 IF NOT FOUND OR r <> 'user' THEN RAISE EXCEPTION 'Войдите в систему'; END IF;
 IF h IS NULL THEN RAISE EXCEPTION 'Сначала заполните фамилию и имя в профиле'; END IF;
 SELECT left(concat_ws(' ',nullif(btrim(last_name),''),nullif(btrim(name),''),nullif(btrim(middle_name),'')),80) INTO actual_tenant
 FROM public.human WHERE id_human=h AND btrim(last_name)<>'' AND btrim(name)<>'';
 IF actual_tenant IS NULL OR length(actual_tenant)<1 OR actual_tenant ~ '[[:cntrl:]]' THEN RAISE EXCEPTION 'Заполните профиль владельца'; END IF;
 IF p_id IS NULL OR p_date IS NULL OR NOT isfinite(p_date) OR p_date NOT BETWEEN date '0001-01-01' AND date '9999-12-31'
 OR p_slot IS NULL OR p_slot NOT BETWEEN 0 AND 10 OR p_zones IS NULL OR p_zones NOT BETWEEN 1 AND 3

 THEN RAISE EXCEPTION 'Проверьте дату, время, зоны и арендатора'; END IF;
 -- Блокируем выбранные тарифы до конца транзакции; проверяем полноту набора.
 PERFORM 1 FROM public.hockey_zone_tariff WHERE (p_zones & zone)<>0 ORDER BY zone FOR SHARE;
 IF (SELECT count(*) FROM public.hockey_zone_tariff WHERE (p_zones & zone)<>0) <> (CASE WHEN p_zones=3 THEN 2 ELSE 1 END)
 THEN RAISE EXCEPTION 'Не настроен тариф выбранной зоны'; END IF;
 IF EXISTS(SELECT 1 FROM public.hockey_zone_tariff WHERE (p_zones & zone)<>0 AND price='NaN'::numeric)
 THEN RAISE EXCEPTION 'Некорректный тариф зоны'; END IF;
 st:=p_date+time '08:00'+p_slot*interval '70 minutes'; en:=st+interval '60 minutes';
 IF st <= (now() AT TIME ZONE 'Asia/Yekaterinburg') THEN RAISE EXCEPTION 'Сеанс уже начался'; END IF;
 INSERT INTO public.hockey_booking(id_booking,id_account,booking_date,slot,tenant) VALUES(p_id,p_account,p_date,p_slot,btrim(actual_tenant));
 FOR t IN SELECT * FROM public.hockey_zone_tariff WHERE (p_zones & zone)<>0 ORDER BY zone LOOP
 -- Блокируем пересекающиеся сеансы исходной модели, включая старые заказы.
 PERFORM pg_advisory_xact_lock(74101,t.id_service);
 IF EXISTS(SELECT 1 FROM public.order_on_rent o2 JOIN public.rent_session s ON s.id_rent_session=o2.id_rent_session JOIN public.accept ac ON ac.id_accept=o2.id_accept
 WHERE s.id_service=t.id_service AND s.start_time<en AND s.end_time>st AND ac.condition<>'Отменён') THEN
 RAISE EXCEPTION 'Одна из зон уже занята' USING ERRCODE='P0001'; END IF;
 INSERT INTO public.rent_session(id_service,price,start_time,end_time) VALUES(t.id_service,t.price,st,en) RETURNING id_rent_session INTO sess;
 INSERT INTO public.accept(condition) VALUES('Новый') RETURNING id_accept INTO a;
 INSERT INTO public.reserve_on_order(price) VALUES(t.price) RETURNING id_reserve_on_order INTO reserve_id;
 INSERT INTO public.order_on_rent(id_human,id_accept,id_reserve_on_order,id_rent_session) VALUES(h,a,reserve_id,sess) RETURNING id_order_on_rent INTO o;
 INSERT INTO public.hockey_booking_zone(id_booking,zone,booking_date,slot,id_order_on_rent) VALUES(p_id,t.zone,p_date,p_slot,o);
 END LOOP;
END $$;
CREATE OR REPLACE FUNCTION public.hockey_change_booking(p_account bigint,p_id uuid,p_action text,p_tenant text DEFAULT NULL,p_price numeric DEFAULT NULL)
RETURNS void LANGUAGE plpgsql SECURITY DEFINER SET search_path TO pg_catalog,pg_temp AS $$
DECLARE b public.hockey_booking%ROWTYPE; r text; next_status text; z record;
BEGIN
 SELECT role INTO r FROM public.hockey_account WHERE id_account=p_account AND id_human IS NOT NULL FOR SHARE;
 SELECT * INTO b FROM public.hockey_booking WHERE id_booking=p_id FOR UPDATE;
 IF NOT FOUND OR r IS NULL OR (r='user' AND b.id_account<>p_account) THEN RAISE EXCEPTION 'Нет доступа к заказу'; END IF;
 IF (r='user' AND p_action<>'cancel') OR
    (r='manager' AND p_action NOT IN ('confirm','cancel')) OR
    (r='administrator' AND p_action NOT IN ('edit','cancel','delete')) OR
    (r<>'administrator' AND p_price IS NOT NULL) THEN RAISE EXCEPTION 'Недостаточно прав для операции'; END IF;
 next_status:=b.status;
 CASE p_action
 WHEN 'confirm' THEN
 IF r<>'manager' OR b.status<>'Новый' OR b.booking_date+time '08:00'+b.slot*interval '70 minutes' <= now() AT TIME ZONE 'Asia/Yekaterinburg' THEN RAISE EXCEPTION 'Подтверждение недоступно'; END IF;
 next_status:='Подтверждён';
 WHEN 'cancel' THEN
 IF b.status NOT IN ('Новый','Подтверждён') OR b.booking_date+time '08:00'+b.slot*interval '70 minutes' <= now() AT TIME ZONE 'Asia/Yekaterinburg' THEN RAISE EXCEPTION 'Отмена недоступна'; END IF;
 next_status:='Отменён';
 WHEN 'edit' THEN
 IF r<>'administrator' OR b.status NOT IN ('Новый','Подтверждён') OR p_tenant IS NOT NULL THEN RAISE EXCEPTION 'Разрешено изменять только цену'; END IF;
 IF p_price IS NOT NULL AND (r<>'administrator' OR p_price<0 OR p_price>9999999999.99 OR p_price='NaN'::numeric OR round(p_price,2)<>p_price) THEN RAISE EXCEPTION 'Недопустимая цена'; END IF;
 IF p_price IS NOT NULL THEN
 UPDATE public.reserve_on_order ro SET price=p_price FROM public.order_on_rent o JOIN public.hockey_booking_zone bz USING(id_order_on_rent) WHERE bz.id_booking=p_id AND ro.id_reserve_on_order=o.id_reserve_on_order;
 END IF;
 WHEN 'delete' THEN
 IF r<>'administrator' OR b.status<>'Отменён' THEN RAISE EXCEPTION 'Удаление доступно администратору только для отменённых заказов'; END IF;
 FOR z IN SELECT o.* FROM public.order_on_rent o JOIN public.hockey_booking_zone bz USING(id_order_on_rent) WHERE bz.id_booking=p_id LOOP
 DELETE FROM public.hockey_booking_zone WHERE id_order_on_rent=z.id_order_on_rent;
 DELETE FROM public.order_on_rent WHERE id_order_on_rent=z.id_order_on_rent;
 DELETE FROM public.accept WHERE id_accept=z.id_accept;
 DELETE FROM public.reserve_on_order WHERE id_reserve_on_order=z.id_reserve_on_order;
 DELETE FROM public.rent_session WHERE id_rent_session=z.id_rent_session AND NOT EXISTS(SELECT 1 FROM public.order_on_rent WHERE id_rent_session=z.id_rent_session);
 END LOOP;
 DELETE FROM public.hockey_booking WHERE id_booking=p_id; RETURN;
 ELSE RAISE EXCEPTION 'Неизвестная операция';
 END CASE;
 UPDATE public.hockey_booking SET status=next_status WHERE id_booking=p_id;
 UPDATE public.hockey_booking_zone SET active=(next_status<>'Отменён') WHERE id_booking=p_id;
 UPDATE public.accept ac SET condition=next_status FROM public.order_on_rent o JOIN public.hockey_booking_zone bz USING(id_order_on_rent) WHERE bz.id_booking=p_id AND ac.id_accept=o.id_accept;
END $$;
REVOKE ALL ON FUNCTION public.hockey_clear_email_verification(),public.hockey_mark_contact_verified(bigint,uuid,bytea,text,text) FROM PUBLIC;
GRANT EXECUTE ON FUNCTION public.hockey_mark_contact_verified(bigint,uuid,bytea,text,text) TO hockey_runtime;
-- COMMIT is managed by Deploy_HockeyCentre.sql
-- OTP validation remains in the trusted local client; public deployment requires server-side OTP.

-- =====================================================================
-- 15/15: Task29-Cancellation_fee.sql
-- Source blob: 42bfe6e8851bd41cf9181deaa69699c3603cb983
-- =====================================================================
-- Task29: educational cancellation calculation; no payment collection.
-- BEGIN is managed by Deploy_HockeyCentre.sql
ALTER TABLE public.hockey_booking ADD COLUMN IF NOT EXISTS cancellation_fee numeric(12,2) NOT NULL DEFAULT 0 CHECK(cancellation_fee>=0);
ALTER TABLE public.hockey_booking ADD COLUMN IF NOT EXISTS cancelled_utc timestamptz;
CREATE OR REPLACE FUNCTION public.hockey_change_booking(p_account bigint,p_id uuid,p_action text,p_tenant text DEFAULT NULL,p_price numeric DEFAULT NULL)
RETURNS void LANGUAGE plpgsql SECURITY DEFINER SET search_path TO pg_catalog,pg_temp AS $$
DECLARE b public.hockey_booking%ROWTYPE; r text; next_status text; z record; amount numeric; cancelled_at timestamptz;
BEGIN
 SELECT role INTO r FROM public.hockey_account WHERE id_account=p_account AND id_human IS NOT NULL FOR SHARE;
 SELECT * INTO b FROM public.hockey_booking WHERE id_booking=p_id FOR UPDATE;
 IF NOT FOUND OR r IS NULL OR (r='user' AND b.id_account<>p_account) THEN RAISE EXCEPTION 'Нет доступа к заказу'; END IF;
 IF (r='user' AND p_action<>'cancel') OR
    (r='manager' AND p_action NOT IN ('confirm','cancel')) OR
    (r='administrator' AND p_action NOT IN ('edit','cancel','delete')) OR
    (r<>'administrator' AND p_price IS NOT NULL) THEN RAISE EXCEPTION 'Недостаточно прав для операции'; END IF;
 next_status:=b.status;
 CASE p_action
 WHEN 'confirm' THEN
 IF r<>'manager' OR b.status<>'Новый' OR b.booking_date+time '08:00'+b.slot*interval '70 minutes' <= now() AT TIME ZONE 'Asia/Yekaterinburg' THEN RAISE EXCEPTION 'Подтверждение недоступно'; END IF;
 next_status:='Подтверждён';
 WHEN 'cancel' THEN
 cancelled_at:=clock_timestamp();
 IF b.status NOT IN ('Новый','Подтверждён') OR b.booking_date+time '08:00'+b.slot*interval '70 minutes' <= cancelled_at AT TIME ZONE 'Asia/Yekaterinburg' THEN RAISE EXCEPTION 'Отмена недоступна'; END IF;
 IF r='user' AND b.booking_date+time '08:00'+b.slot*interval '70 minutes' < (cancelled_at AT TIME ZONE 'Asia/Yekaterinburg')+interval '24 hours' THEN
  SELECT coalesce(price,0) INTO amount FROM public.hockey_order_report WHERE id_booking=p_id;
 ELSE amount:=0; END IF;
 UPDATE public.hockey_booking SET cancellation_fee=round(coalesce(amount,0)/5,2),cancelled_utc=cancelled_at WHERE id_booking=p_id;
 next_status:='Отменён';
 WHEN 'edit' THEN
 IF r<>'administrator' OR b.status NOT IN ('Новый','Подтверждён') OR p_tenant IS NOT NULL THEN RAISE EXCEPTION 'Разрешено изменять только цену'; END IF;
 IF p_price IS NOT NULL AND (r<>'administrator' OR p_price<0 OR p_price>9999999999.99 OR p_price='NaN'::numeric OR round(p_price,2)<>p_price) THEN RAISE EXCEPTION 'Недопустимая цена'; END IF;
 IF p_price IS NOT NULL THEN
 UPDATE public.reserve_on_order ro SET price=p_price FROM public.order_on_rent o JOIN public.hockey_booking_zone bz USING(id_order_on_rent) WHERE bz.id_booking=p_id AND ro.id_reserve_on_order=o.id_reserve_on_order;
 END IF;
 WHEN 'delete' THEN
 IF r<>'administrator' OR b.status<>'Отменён' THEN RAISE EXCEPTION 'Удаление доступно администратору только для отменённых заказов'; END IF;
 FOR z IN SELECT o.* FROM public.order_on_rent o JOIN public.hockey_booking_zone bz USING(id_order_on_rent) WHERE bz.id_booking=p_id LOOP
 DELETE FROM public.hockey_booking_zone WHERE id_order_on_rent=z.id_order_on_rent;
 DELETE FROM public.order_on_rent WHERE id_order_on_rent=z.id_order_on_rent;
 DELETE FROM public.accept WHERE id_accept=z.id_accept;
 DELETE FROM public.reserve_on_order WHERE id_reserve_on_order=z.id_reserve_on_order;
 DELETE FROM public.rent_session WHERE id_rent_session=z.id_rent_session AND NOT EXISTS(SELECT 1 FROM public.order_on_rent WHERE id_rent_session=z.id_rent_session);
 END LOOP;
 DELETE FROM public.hockey_booking WHERE id_booking=p_id; RETURN;
 ELSE RAISE EXCEPTION 'Неизвестная операция';
 END CASE;
 UPDATE public.hockey_booking SET status=next_status WHERE id_booking=p_id;
 UPDATE public.hockey_booking_zone SET active=(next_status<>'Отменён') WHERE id_booking=p_id;
 UPDATE public.accept ac SET condition=next_status FROM public.order_on_rent o JOIN public.hockey_booking_zone bz USING(id_order_on_rent) WHERE bz.id_booking=p_id AND ac.id_accept=o.id_accept;
END $$;
-- COMMIT is managed by Deploy_HockeyCentre.sql

-- Итоговая проверка обязательных объектов до фиксации транзакции.
DO $deploy_check$
BEGIN
 IF to_regclass('public.hockey_account') IS NULL OR to_regclass('public.hockey_booking') IS NULL OR to_regclass('public.hockey_device_session') IS NULL THEN
  RAISE EXCEPTION 'Отсутствуют обязательные таблицы приложения';
 END IF;
 IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname='hockey_runtime') THEN
  RAISE EXCEPTION 'Отсутствует роль hockey_runtime';
 END IF;
 IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema='public' AND table_name='hockey_booking' AND column_name='cancellation_fee') THEN
  RAISE EXCEPTION 'Не установлена миграция Task29';
 END IF;
END $deploy_check$;
COMMIT;
SELECT current_database() AS database_name, count(*) AS public_tables FROM information_schema.tables WHERE table_schema='public' AND table_type='BASE TABLE';
