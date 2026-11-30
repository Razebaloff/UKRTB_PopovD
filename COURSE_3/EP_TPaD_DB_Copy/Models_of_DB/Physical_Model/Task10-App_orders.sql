-- Выполнить после Task9. Исходные 12 таблиц и учебные строки не удаляются.
BEGIN;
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
COMMIT;
