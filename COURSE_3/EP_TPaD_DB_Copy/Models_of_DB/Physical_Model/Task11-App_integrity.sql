-- Выполнить после Task10. Дополнительные проверки и администрирование.
BEGIN;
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
COMMIT;
