-- Task27: after Task26; execute as database owner.
BEGIN;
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
COMMIT;
-- OTP validation remains in the trusted local client; public deployment requires server-side OTP.
