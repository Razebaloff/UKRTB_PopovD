-- Запустить в отдельной ТЕСТОВОЙ HockeyCentre после Task3,6,9,10,11,13,14,15.
-- Проверяет ограничения и связанный процесс. Все изменения откатываются.
BEGIN;
DO $$
DECLARE u bigint; u2 bigint; m bigint; a bigint; h integer; b uuid:=gen_random_uuid(); b2 uuid:=gen_random_uuid();
 d date:=(now() AT TIME ZONE 'Asia/Yekaterinburg')::date+3650; prefix text:=gen_random_uuid()::text;
 rejected boolean; cnt integer;
BEGIN
 INSERT INTO public.human(last_name,name) VALUES('Тест','Пользователь') RETURNING id_human INTO h;
 INSERT INTO public.hockey_account(id_human,login,email,password_salt,password_hash,password_iterations,role)
 VALUES(h,prefix||'u',prefix||'u@example.invalid',decode(repeat('ab',24),'hex'),decode(repeat('ab',32),'hex'),600000,'user') RETURNING id_account INTO u;
 INSERT INTO public.hockey_account(login,email,password_salt,password_hash,password_iterations,role)
 VALUES(prefix||'v',prefix||'v@example.invalid',decode(repeat('ab',24),'hex'),decode(repeat('ab',32),'hex'),600000,'user') RETURNING id_account INTO u2;
 INSERT INTO public.hockey_account(login,email,password_salt,password_hash,password_iterations,role)
 VALUES(prefix||'m',prefix||'m@example.invalid',decode(repeat('ab',24),'hex'),decode(repeat('ab',32),'hex'),600000,'manager') RETURNING id_account INTO m;
 INSERT INTO public.hockey_account(login,email,password_salt,password_hash,password_iterations,role)
 VALUES(prefix||'a',prefix||'a@example.invalid',decode(repeat('ab',24),'hex'),decode(repeat('ab',32),'hex'),600000,'administrator') RETURNING id_account INTO a;
 PERFORM public.hockey_save_profile(u2,'Тест','Другой','');
 PERFORM public.hockey_save_profile(m,'Тест','Менеджер','');
 PERFORM public.hockey_save_profile(a,'Тест','Администратор','');
 rejected:=false;
 BEGIN PERFORM public.hockey_save_profile(u,NULL,'Иван',''); EXCEPTION WHEN raise_exception THEN rejected:=true; END;
 IF NOT rejected THEN RAISE EXCEPTION 'Валидация: NULL фамилия'; END IF;
 rejected:=false;
 BEGIN PERFORM public.hockey_create_booking(b,u,d,0,NULL,'Тест'); EXCEPTION WHEN raise_exception THEN rejected:=true; END;
 IF NOT rejected OR EXISTS(SELECT 1 FROM public.hockey_booking WHERE id_booking=b) THEN RAISE EXCEPTION 'Валидация: NULL зоны'; END IF;
 rejected:=false;
 BEGIN PERFORM public.hockey_create_booking(b,u,d,0,1,E'\t'); EXCEPTION WHEN raise_exception THEN rejected:=true; END;
 IF NOT rejected THEN RAISE EXCEPTION 'Валидация: пустой арендатор'; END IF;
 rejected:=false;
 BEGIN PERFORM public.hockey_create_booking(b,u,d,11,1,'Тест'); EXCEPTION WHEN raise_exception THEN rejected:=true; END;
 IF NOT rejected THEN RAISE EXCEPTION 'Валидация: недопустимый слот'; END IF;
 PERFORM public.hockey_create_booking(b,u,d,0,1,'Тестовая команда');
 PERFORM public.hockey_change_booking(u,b,'edit','Изменено владельцем');
 IF NOT EXISTS(SELECT 1 FROM public.hockey_order_report WHERE id_booking=b AND tenant='Изменено владельцем' AND status='Новый') THEN RAISE EXCEPTION 'CRUD: изменение владельцем не сохранено'; END IF;
 rejected:=false;
 BEGIN PERFORM public.hockey_change_booking(u,b,'delete'); EXCEPTION WHEN raise_exception THEN rejected:=true; END;
 IF NOT rejected THEN RAISE EXCEPTION 'CRUD: пользователь удалил заказ'; END IF;
 rejected:=false;
 BEGIN PERFORM public.hockey_create_booking(b2,u2,d,0,3,'Конфликт'); EXCEPTION WHEN raise_exception OR unique_violation THEN rejected:=true; END;
 IF NOT rejected OR EXISTS(SELECT 1 FROM public.hockey_booking WHERE id_booking=b2) THEN RAISE EXCEPTION 'Нарушена атомарность'; END IF;
 PERFORM public.hockey_create_booking(b2,u2,d,0,2,'Вторая команда');
 rejected:=false;
 BEGIN PERFORM public.hockey_change_booking(u2,b,'cancel'); EXCEPTION WHEN raise_exception THEN rejected:=true; END;
 IF NOT rejected THEN RAISE EXCEPTION 'Чужой заказ доступен'; END IF;
 rejected:=false;
 BEGIN PERFORM public.hockey_change_booking(u,b,'confirm'); EXCEPTION WHEN raise_exception THEN rejected:=true; END;
 IF NOT rejected THEN RAISE EXCEPTION 'Пользователь подтвердил заказ'; END IF;
 rejected:=false;
 BEGIN PERFORM public.hockey_change_booking(a,b,'confirm'); EXCEPTION WHEN raise_exception THEN rejected:=true; END;
 IF NOT rejected THEN RAISE EXCEPTION 'Администратор подтвердил заказ вместо менеджера'; END IF;
 rejected:=false;
 BEGIN PERFORM public.hockey_change_booking(m,b,'edit','Запрещено',10); EXCEPTION WHEN raise_exception THEN rejected:=true; END;
 IF NOT rejected THEN RAISE EXCEPTION 'Менеджер изменил цену'; END IF;
 rejected:=false;
 BEGIN PERFORM public.hockey_create_booking(gen_random_uuid(),m,d,1,1,'Запрещено'); EXCEPTION WHEN raise_exception THEN rejected:=true; END;
 IF NOT rejected THEN RAISE EXCEPTION 'Менеджер создал клиентскую бронь'; END IF;
 PERFORM public.hockey_change_booking(m,b,'confirm');
 rejected:=false;
 BEGIN PERFORM public.hockey_change_booking(u,b,'edit','Запрещено'); EXCEPTION WHEN raise_exception THEN rejected:=true; END;
 IF NOT rejected THEN RAISE EXCEPTION 'CRUD: пользователь изменил подтверждённый заказ'; END IF;
 rejected:=false;
 BEGIN PERFORM public.hockey_change_booking(a,b,'delete'); EXCEPTION WHEN raise_exception THEN rejected:=true; END;
 IF NOT rejected THEN RAISE EXCEPTION 'CRUD: администратор удалил активный заказ'; END IF;
 rejected:=false;
 BEGIN PERFORM public.hockey_change_booking(a,b,'edit','Тест',-1); EXCEPTION WHEN raise_exception THEN rejected:=true; END;
 IF NOT rejected THEN RAISE EXCEPTION 'Валидация: отрицательная цена'; END IF;
 rejected:=false;
 BEGIN PERFORM public.hockey_change_booking(a,b,'edit','Тест',1.001); EXCEPTION WHEN raise_exception THEN rejected:=true; END;
 IF NOT rejected THEN RAISE EXCEPTION 'Валидация: дробная копейка'; END IF;
 rejected:=false;
 BEGIN PERFORM public.hockey_change_booking(a,b,'edit','Тест','NaN'::numeric); EXCEPTION WHEN raise_exception THEN rejected:=true; END;
 IF NOT rejected THEN RAISE EXCEPTION 'Валидация: NaN'; END IF;
 PERFORM public.hockey_change_booking(a,b,'edit','Изменённая команда',1234.50);
 IF NOT EXISTS(SELECT 1 FROM public.hockey_order_report WHERE id_booking=b AND price=1234.50 AND status='Подтверждён' AND tenant='Изменённая команда') THEN RAISE EXCEPTION 'Отчёт не отражает изменения'; END IF;
 rejected:=false;
 BEGIN PERFORM public.hockey_change_booking(u,b,'receive'); EXCEPTION WHEN raise_exception THEN rejected:=true; END;
 IF NOT rejected THEN RAISE EXCEPTION 'Преждевременное получение'; END IF;
 -- Имитируем завершённый сеанс только в тестовой транзакции.
 UPDATE public.hockey_booking SET booking_date=d-7300 WHERE id_booking=b;
 UPDATE public.rent_session s SET start_time=s.start_time-interval '7300 days',end_time=s.end_time-interval '7300 days'
 FROM public.order_on_rent o JOIN public.hockey_booking_zone z USING(id_order_on_rent) WHERE z.id_booking=b AND s.id_rent_session=o.id_rent_session;
 PERFORM public.hockey_change_booking(u,b,'receive');
 IF NOT EXISTS(SELECT 1 FROM public.hockey_booking WHERE id_booking=b AND status='Получен') THEN RAISE EXCEPTION 'Получение не записано'; END IF;
 PERFORM public.hockey_change_booking(u2,b2,'cancel');
 IF EXISTS(SELECT 1 FROM public.hockey_booking_zone WHERE id_booking=b2 AND active) THEN RAISE EXCEPTION 'Зона не освобождена'; END IF;
 PERFORM public.hockey_change_booking(a,b2,'delete');
 IF EXISTS(SELECT 1 FROM public.hockey_booking WHERE id_booking=b2) THEN RAISE EXCEPTION 'Удаление не выполнено'; END IF;
 rejected:=false;
 BEGIN PERFORM public.hockey_set_role(u,u2,'administrator'); EXCEPTION WHEN raise_exception THEN rejected:=true; END;
 IF NOT rejected THEN RAISE EXCEPTION 'Повышение прав без администратора'; END IF;
 rejected:=false;
 BEGIN PERFORM public.hockey_set_role(a,u2,'manager'); EXCEPTION WHEN raise_exception OR insufficient_privilege THEN rejected:=true; END;
 IF NOT rejected THEN RAISE EXCEPTION 'Прикладной администратор назначил роль'; END IF;
 IF NOT EXISTS(SELECT 1 FROM public.hockey_account WHERE id_account=u2 AND role='user') THEN RAISE EXCEPTION 'Роль изменена'; END IF;
 RAISE NOTICE 'OK: конфликт, атомарность, права, подтверждение, редактирование, получение, отмена, удаление, роли, отчёт.';
END $$;
ROLLBACK;
