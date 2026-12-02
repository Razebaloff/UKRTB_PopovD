-- Task22: contact profile checks. Run after Task21 in test database, rollback.
BEGIN;
DO $$
DECLARE a bigint; suffix text:=replace(gen_random_uuid()::text,'-','');
BEGIN
 INSERT INTO public.hockey_account(login,email,password_salt,password_hash,password_iterations)
 VALUES('phone_'||suffix,'phone'||suffix||'@example.invalid',decode(repeat('11',24),'hex'),decode(repeat('22',32),'hex'),600000)
 RETURNING id_account INTO a;
 PERFORM public.hockey_save_profile_contact(a,'Иванов','Иван','','+79001234567','user');
 IF (SELECT phone FROM public.hockey_account WHERE id_account=a) IS DISTINCT FROM '+79001234567' THEN
  RAISE EXCEPTION 'Phone save failed';
 END IF;
 BEGIN
  PERFORM public.hockey_save_profile_contact(a,'Изменено','Иван','','123','user');
  RAISE EXCEPTION 'Invalid phone accepted' USING ERRCODE='XX000';
 EXCEPTION WHEN raise_exception THEN NULL; END;
 IF (SELECT h.last_name FROM public.hockey_account ac JOIN public.human h USING(id_human) WHERE ac.id_account=a) IS DISTINCT FROM 'Иванов' THEN
  RAISE EXCEPTION 'Failed update changed profile';
 END IF;
 BEGIN
  PERFORM public.hockey_save_profile_contact(a,'Иванов','Иван','','+79001234567','manager');
  RAISE EXCEPTION 'Wrong role accepted' USING ERRCODE='XX000';
 EXCEPTION WHEN raise_exception THEN NULL; END;
 PERFORM public.hockey_save_profile_contact(a,'Иванов','Иван','','','user');
 IF (SELECT phone FROM public.hockey_account WHERE id_account=a) IS NOT NULL THEN RAISE EXCEPTION 'Phone clear failed'; END IF;
 RAISE NOTICE 'Contact checks: PASS';
END $$;
ROLLBACK;
