-- Task30: isolated rollback checks for cancellation. Run after Task29.
BEGIN;
DO $$
DECLARE u bigint; m bigint; a bigint; other_user bigint; suffix text:=replace(gen_random_uuid()::text,'-','');
 b1 uuid:=gen_random_uuid(); b2 uuid:=gen_random_uuid(); b3 uuid:=gen_random_uuid(); next_day date; next_slot integer;
 local_now timestamp:=clock_timestamp() AT TIME ZONE 'Asia/Yekaterinburg'; rejected boolean;
BEGIN
 INSERT INTO public.hockey_account(login,email,password_salt,password_hash,password_iterations)
 VALUES(suffix||'u',suffix||'u@example.invalid',decode(repeat('11',24),'hex'),decode(repeat('22',32),'hex'),600000) RETURNING id_account INTO u;
 INSERT INTO public.hockey_account(login,email,password_salt,password_hash,password_iterations)
 VALUES(suffix||'o',suffix||'o@example.invalid',decode(repeat('11',24),'hex'),decode(repeat('22',32),'hex'),600000) RETURNING id_account INTO other_user;
 INSERT INTO public.hockey_account(login,email,password_salt,password_hash,password_iterations,role)
 VALUES(suffix||'m',suffix||'m@example.invalid',decode(repeat('11',24),'hex'),decode(repeat('22',32),'hex'),600000,'manager') RETURNING id_account INTO m;
 INSERT INTO public.hockey_account(login,email,password_salt,password_hash,password_iterations,role)
 VALUES(suffix||'a',suffix||'a@example.invalid',decode(repeat('11',24),'hex'),decode(repeat('22',32),'hex'),600000,'administrator') RETURNING id_account INTO a;
 PERFORM public.hockey_save_profile(u,'Тестов','Клиент','');
 PERFORM public.hockey_save_profile(other_user,'Тестов','Другой','');
 PERFORM public.hockey_save_profile(m,'Тестов','Менеджер','');
 PERFORM public.hockey_save_profile(a,'Тестов','Администратор','');
 SELECT d.day::date,g.slot INTO next_day,next_slot
 FROM generate_series(local_now::date::timestamp,(local_now::date+1)::timestamp,interval '1 day') d(day)
 CROSS JOIN generate_series(0,10) g(slot)
 WHERE d.day+interval '8 hours'+g.slot*interval '70 minutes'>local_now+interval '2 minutes'
 AND d.day+interval '8 hours'+g.slot*interval '70 minutes'<local_now+interval '24 hours'
 ORDER BY d.day,g.slot LIMIT 1;
 IF next_day IS NULL THEN RAISE EXCEPTION 'Missing future slot'; END IF;
 PERFORM public.hockey_create_booking(b1,u,next_day,next_slot,3,'Тест');
 PERFORM public.hockey_change_booking(a,b1,'edit',NULL,1234.56);
 rejected:=false;
 BEGIN PERFORM public.hockey_change_booking(other_user,b1,'cancel'); EXCEPTION WHEN raise_exception THEN rejected:=true; END;
 IF NOT rejected THEN RAISE EXCEPTION 'Non-owner cancellation accepted'; END IF;
 PERFORM public.hockey_change_booking(u,b1,'cancel');
 IF NOT EXISTS(SELECT 1 FROM public.hockey_booking WHERE id_booking=b1 AND status='Отменён' AND cancellation_fee=493.82 AND cancelled_utc IS NOT NULL)
 THEN RAISE EXCEPTION 'Incorrect two-zone fee'; END IF;
 IF EXISTS(SELECT 1 FROM public.hockey_booking_zone WHERE id_booking=b1 AND active) THEN RAISE EXCEPTION 'Zone not released'; END IF;
 rejected:=false;
 BEGIN PERFORM public.hockey_change_booking(u,b1,'cancel'); EXCEPTION WHEN raise_exception THEN rejected:=true; END;
 IF NOT rejected OR (SELECT cancellation_fee FROM public.hockey_booking WHERE id_booking=b1)<>493.82 THEN RAISE EXCEPTION 'Repeated cancellation changed fee'; END IF;
 PERFORM public.hockey_create_booking(b2,u,local_now::date+2,0,1,'Тест');
 PERFORM public.hockey_change_booking(a,b2,'edit',NULL,1234.56);
 PERFORM public.hockey_change_booking(u,b2,'cancel');
 IF NOT EXISTS(SELECT 1 FROM public.hockey_booking WHERE id_booking=b2 AND status='Отменён' AND cancellation_fee=0) THEN RAISE EXCEPTION 'Early cancellation fee'; END IF;
 PERFORM public.hockey_create_booking(b3,u,next_day,next_slot,1,'Тест');
 PERFORM public.hockey_change_booking(a,b3,'edit',NULL,1234.56);
 PERFORM public.hockey_change_booking(m,b3,'cancel');
 IF NOT EXISTS(SELECT 1 FROM public.hockey_booking WHERE id_booking=b3 AND status='Отменён' AND cancellation_fee=0) THEN RAISE EXCEPTION 'Staff cancellation charged user'; END IF;
 RAISE NOTICE 'Cancellation fee checks: PASS';
END $$;
ROLLBACK;
