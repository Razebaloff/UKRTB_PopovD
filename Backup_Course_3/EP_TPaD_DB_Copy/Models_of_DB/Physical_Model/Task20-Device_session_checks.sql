-- Task20: тесты устройства. Запуск владельцем в тестовой БД после Task19.
-- Все изменения откатываются. Проверяются токены, отзыв, изоляция устройств и смена роли.
BEGIN;
DO $$
DECLARE a bigint; b bigint; d1 uuid:=gen_random_uuid(); d2 uuid:=gen_random_uuid();
 t1 bytea:=sha256(convert_to(gen_random_uuid()::text,'UTF8'));
 t2 bytea:=sha256(convert_to(gen_random_uuid()::text,'UTF8'));
 t3 bytea:=sha256(convert_to(gen_random_uuid()::text,'UTF8'));
 t4 bytea:=sha256(convert_to(gen_random_uuid()::text,'UTF8'));
 t5 bytea:=sha256(convert_to(gen_random_uuid()::text,'UTF8'));
 suffix text:=replace(gen_random_uuid()::text,'-','');
BEGIN
 INSERT INTO public.hockey_account(login,email,password_salt,password_hash,password_iterations)
 VALUES('testA_'||suffix,'a'||suffix||'@example.invalid',decode(repeat('11',24),'hex'),decode(repeat('22',32),'hex'),600000)
 RETURNING id_account INTO a;
 INSERT INTO public.hockey_account(login,email,password_salt,password_hash,password_iterations)
 VALUES('testB_'||suffix,'b'||suffix||'@example.invalid',decode(repeat('33',24),'hex'),decode(repeat('44',32),'hex'),600000)
 RETURNING id_account INTO b;
 PERFORM public.hockey_issue_device_session(a,d1,t1);
 PERFORM public.hockey_issue_device_session(b,d1,t2);
 PERFORM public.hockey_issue_device_session(a,d2,t3);
 IF (SELECT id_account FROM public.hockey_resolve_device_session(d1,t1)) IS DISTINCT FROM a THEN RAISE EXCEPTION 'A resolve'; END IF;
 IF (SELECT id_account FROM public.hockey_resolve_device_session(d1,t2)) IS DISTINCT FROM b THEN RAISE EXCEPTION 'B resolve'; END IF;
 IF EXISTS(SELECT 1 FROM public.hockey_resolve_device_session(d2,t1)) THEN RAISE EXCEPTION 'Wrong device'; END IF;
 PERFORM public.hockey_revoke_device_session(d1,t1);
 IF EXISTS(SELECT 1 FROM public.hockey_resolve_device_session(d1,t1)) THEN RAISE EXCEPTION 'Logout failed'; END IF;
 IF (SELECT id_account FROM public.hockey_resolve_device_session(d1,t2)) IS DISTINCT FROM b OR
    (SELECT id_account FROM public.hockey_resolve_device_session(d2,t3)) IS DISTINCT FROM a THEN RAISE EXCEPTION 'Logout affected other sessions'; END IF;
 UPDATE public.hockey_account SET role='manager' WHERE id_account=a;
 IF EXISTS(SELECT 1 FROM public.hockey_resolve_device_session(d2,t3)) THEN RAISE EXCEPTION 'Role invalidation failed'; END IF;
 PERFORM public.hockey_issue_device_session(b,d1,t4);
 IF EXISTS(SELECT 1 FROM public.hockey_resolve_device_session(d1,t2)) OR
    (SELECT id_account FROM public.hockey_resolve_device_session(d1,t4)) IS DISTINCT FROM b THEN RAISE EXCEPTION 'Rotation failed'; END IF;
 PERFORM public.hockey_issue_device_session(b,d2,t5);
 UPDATE public.hockey_account SET password_hash=decode(repeat('55',32),'hex') WHERE id_account=b;
 IF EXISTS(SELECT 1 FROM public.hockey_resolve_device_session(d1,t4)) OR
    EXISTS(SELECT 1 FROM public.hockey_resolve_device_session(d2,t5)) THEN RAISE EXCEPTION 'Password invalidation failed'; END IF;
 IF has_table_privilege('hockey_runtime','public.hockey_device_session','SELECT,INSERT,UPDATE,DELETE') THEN
    RAISE EXCEPTION 'Runtime must not have direct session table access'; END IF;
 RAISE NOTICE 'Device session checks: PASS';
END $$;
ROLLBACK;
