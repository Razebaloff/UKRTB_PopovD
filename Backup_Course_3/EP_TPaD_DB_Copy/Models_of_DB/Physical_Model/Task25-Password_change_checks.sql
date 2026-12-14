-- Task25: isolated rollback checks after Task24. Run in a test database as owner.
BEGIN;
DO $$
DECLARE a bigint; b bigint; d1 uuid:=gen_random_uuid(); d2 uuid:=gen_random_uuid();
 t1 bytea:=sha256(convert_to(gen_random_uuid()::text,'UTF8'));
 t2 bytea:=sha256(convert_to(gen_random_uuid()::text,'UTF8'));
 t3 bytea:=sha256(convert_to(gen_random_uuid()::text,'UTF8'));
 suffix text:=left(replace(gen_random_uuid()::text,'-',''),16);
 addr text:='a'||suffix||'@example.invalid';
BEGIN
 INSERT INTO public.hockey_account(login,email,password_salt,password_hash,password_iterations)
 VALUES('pwA_'||suffix,addr,decode(repeat('11',24),'hex'),decode(repeat('22',32),'hex'),600000)
 RETURNING id_account INTO a;
 INSERT INTO public.hockey_account(login,email,password_salt,password_hash,password_iterations)
 VALUES('pwB_'||suffix,'b'||suffix||'@example.invalid',decode(repeat('33',24),'hex'),decode(repeat('44',32),'hex'),600000)
 RETURNING id_account INTO b;
 UPDATE public.hockey_account SET phone='+79000000001' WHERE id_account=a;
 PERFORM public.hockey_issue_device_session(a,d1,t1);
 PERFORM public.hockey_issue_device_session(a,d2,t2);
 PERFORM public.hockey_issue_device_session(b,d1,t3);
 IF (SELECT verified_phone FROM public.hockey_password_contacts(a,d1,t1)) IS DISTINCT FROM '' THEN
  RAISE EXCEPTION 'Unverified number exposed'; END IF;
 BEGIN
  PERFORM public.hockey_change_password(a,d1,t1,'sms','+79000000001',decode(repeat('55',24),'hex'),decode(repeat('66',32),'hex'),600000,true);
  RAISE EXCEPTION 'Unverified SMS accepted' USING ERRCODE='XX000';
 EXCEPTION WHEN raise_exception THEN NULL; END;
 IF (SELECT count(*) FROM public.hockey_device_session WHERE id_account=a)<>2 THEN RAISE EXCEPTION 'Failed challenge revoked sessions'; END IF;
 PERFORM public.hockey_mark_registration_phone(a,'+79000000001');
 IF (SELECT verified_phone FROM public.hockey_password_contacts(a,d1,t1)) IS DISTINCT FROM '+79000000001' THEN RAISE EXCEPTION 'Phone verification failed'; END IF;
 PERFORM public.hockey_change_password(a,d1,t1,'sms','+79000000001',decode(repeat('55',24),'hex'),decode(repeat('66',32),'hex'),600000,true);
 IF NOT EXISTS(SELECT 1 FROM public.hockey_resolve_device_session(d1,t1)) OR EXISTS(SELECT 1 FROM public.hockey_resolve_device_session(d2,t2)) THEN
  RAISE EXCEPTION 'Keep-current policy failed'; END IF;
 IF (SELECT password_hash FROM public.hockey_account WHERE id_account=a) IS DISTINCT FROM decode(repeat('66',32),'hex') THEN RAISE EXCEPTION 'Password hash not updated'; END IF;
 PERFORM public.hockey_issue_device_session(a,d2,t2);
 UPDATE public.hockey_account SET phone='+79000000002' WHERE id_account=a;
 IF (SELECT verified_phone FROM public.hockey_password_contacts(a,d1,t1)) IS DISTINCT FROM '' THEN RAISE EXCEPTION 'Changed contact still trusted'; END IF;
 IF to_regprocedure('public.hockey_mark_contact_verified(bigint,uuid,bytea,text,text)') IS NOT NULL THEN
  EXECUTE 'SELECT public.hockey_mark_contact_verified($1,$2,$3,$4,$5)' USING a,d1,t1,'email',addr;
 END IF;
 PERFORM public.hockey_change_password(a,d1,t1,'email',addr,decode(repeat('77',24),'hex'),decode(repeat('88',32),'hex'),600000,false);
 IF EXISTS(SELECT 1 FROM public.hockey_device_session WHERE id_account=a) THEN RAISE EXCEPTION 'Full logout failed'; END IF;
 IF (SELECT id_account FROM public.hockey_resolve_device_session(d1,t3)) IS DISTINCT FROM b THEN RAISE EXCEPTION 'Unrelated account lost'; END IF;
 RAISE NOTICE 'Password change checks: PASS';
END $$;
ROLLBACK;
