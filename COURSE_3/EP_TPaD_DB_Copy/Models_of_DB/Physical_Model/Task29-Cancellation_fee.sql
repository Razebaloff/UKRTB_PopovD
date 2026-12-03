-- Task29: educational cancellation calculation; no payment collection.
BEGIN;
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
COMMIT;
