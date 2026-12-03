-- Task31: ONE-TIME destructive maintenance. Run only on the intended educational database.
-- Removes every application booking and all legacy rental orders, not accounts, tariffs, or profiles.
-- Stop all application clients before running. Take a backup if any orders must be retained.
BEGIN;
LOCK TABLE public.hockey_booking,public.hockey_booking_zone,public.order_on_rent,public.reserve_on_order,public.accept,public.rent_session IN ACCESS EXCLUSIVE MODE;
CREATE TEMP TABLE purge_rent_links ON COMMIT DROP AS SELECT DISTINCT id_reserve_on_order,id_accept,id_rent_session FROM public.order_on_rent;
DELETE FROM public.hockey_booking_zone;
DELETE FROM public.hockey_booking;
DELETE FROM public.order_on_rent;
DELETE FROM public.reserve_on_order r USING purge_rent_links p WHERE r.id_reserve_on_order=p.id_reserve_on_order;
DELETE FROM public.accept a USING purge_rent_links p WHERE a.id_accept=p.id_accept;
DELETE FROM public.rent_session s USING purge_rent_links p WHERE s.id_rent_session=p.id_rent_session;
DO $$ BEGIN
 IF EXISTS(SELECT 1 FROM public.hockey_booking) OR EXISTS(SELECT 1 FROM public.hockey_booking_zone) OR EXISTS(SELECT 1 FROM public.order_on_rent) THEN
 RAISE EXCEPTION 'Очистка заказов не завершена'; END IF;
END $$;
COMMIT;
SELECT (SELECT count(*) FROM public.hockey_booking) AS app_orders,(SELECT count(*) FROM public.order_on_rent) AS rental_orders,(SELECT count(*) FROM public.hockey_account) AS accounts_preserved;
