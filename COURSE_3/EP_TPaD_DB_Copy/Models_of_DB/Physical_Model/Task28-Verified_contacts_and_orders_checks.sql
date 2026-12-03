-- Task28: run after Task27 in an isolated test database. All test rows roll back.
BEGIN;
DO $$
DECLARE u bigint; other_user bigint; manager_id bigint; admin_id bigint;
 d1 uuid:=gen_random_uuid(); d2 uuid:=gen_random_uuid();
 t1 bytea:=sha256(convert_to(gen_random_uuid()::text,'UTF8'));
 t2 bytea:=sha256(convert_to(gen_random_uuid()::text,'UTF8'));
 prefix text:=replace(gen_random_uuid()::text,'-','');
 addr text:=prefix||'@example.invalid'; newaddr text:=prefix||'new@example.invalid';
 b uuid:=gen_random_uuid(); bookdate date:=(now() AT TIME ZONE 'Asia/Yekaterinburg')::date+3650;
 rejected boolean;
BEGIN
 INSERT INTO public.hockey_account(login,email,password_salt,password_hash,password_iterations)
 VALUES(prefix||'u',addr,decode(repeat('11',24),'hex'),decode(repeat('22',32),'hex'),600000) RETURNING id_account INTO u;
 INSERT INTO public.hockey_account(login,email,password_salt,password_hash,password_iterations)
 VALUES(prefix||'o',prefix||'o@example.invalid',decode(repeat('11',24),'hex'),decode(repeat('22',32),'hex'),600000) RETURNING id_account INTO other_user;
 INSERT INTO public.hockey_account(login,email,password_salt,password_hash,password_iterations,role)
 VALUES(prefix||'m',prefix||'m@example.invalid',decode(repeat('11',24),'hex'),decode(repeat('22',32),'hex'),600000,'manager') RETURNING id_account INTO manager_id;
 INSERT INTO public.hockey_account(login,email,password_salt,password_hash,password_iterations,role)
 VALUES(prefix||'a',prefix||'a@example.invalid',decode(repeat('11',24),'hex'),decode(repeat('22',32),'hex'),600000,'administrator') RETURNING id_account INTO admin_id;
 PERFORM public.hockey_save_profile_contact(u,'Тестов','Иван','Иванович','+79000000001','user');
 PERFORM public.hockey_save_profile(other_user,'Тестов','Другой','');
 PERFORM public.hockey_save_profile(manager_id,'Тестов','Менеджер','');
 PERFORM public.hockey_save_profile(admin_id,'Тестов','Администратор','');
 -- Simulate a successfully validated real registration OTP from the trusted client.
 PERFORM public.hockey_mark_registration_phone(u,'+79000000001');
 IF NOT EXISTS(SELECT 1 FROM public.hockey_account WHERE id_account=u AND phone_verified_utc IS NOT NULL AND email_verified_utc IS NULL)
 THEN RAISE EXCEPTION 'Registration must verify only SMS contact'; END IF;
 PERFORM public.hockey_issue_device_session(u,d1,t1);
 PERFORM public.hockey_issue_device_session(other_user,d2,t2);
 IF (SELECT email FROM public.hockey_password_contacts(u,d1,t1)) IS DISTINCT FROM ''
 THEN RAISE EXCEPTION 'Unverified email exposed for password change'; END IF;
 rejected:=false;
 BEGIN PERFORM public.hockey_mark_contact_verified(u,d2,t2,'email',addr); EXCEPTION WHEN raise_exception THEN rejected:=true; END;
 IF NOT rejected THEN RAISE EXCEPTION 'Cross-account verification accepted'; END IF;
 rejected:=false;
 BEGIN PERFORM public.hockey_mark_contact_verified(u,d1,t1,'email','wrong@example.invalid'); EXCEPTION WHEN raise_exception THEN rejected:=true; END;
 IF NOT rejected THEN RAISE EXCEPTION 'Wrong contact verification accepted'; END IF;
 PERFORM public.hockey_mark_contact_verified(u,d1,t1,'email',addr);
 IF (SELECT email FROM public.hockey_password_contacts(u,d1,t1)) IS DISTINCT FROM addr
 THEN RAISE EXCEPTION 'Email verification not persistent'; END IF;
 PERFORM public.hockey_save_profile_contact(u,'Тестов','Иван','Иванович','+79000000002','user');
 IF (SELECT verified_phone FROM public.hockey_password_contacts(u,d1,t1)) IS DISTINCT FROM ''
 THEN RAISE EXCEPTION 'Changed phone still verified'; END IF;
 -- Trusted client has separately confirmed both new contact codes before saving.
 PERFORM public.hockey_update_account_contact(u,d1,t1,prefix||'u',addr,'+79000000002',
  prefix||'u',newaddr,'+79000000003');
 IF (SELECT email FROM public.hockey_password_contacts(u,d1,t1)) IS DISTINCT FROM newaddr
 OR (SELECT verified_phone FROM public.hockey_password_contacts(u,d1,t1)) IS DISTINCT FROM '+79000000003'
 THEN RAISE EXCEPTION 'Verified contact edit not persistent'; END IF;
 -- Booking's display name is taken from the owner, not the argument.
 PERFORM public.hockey_create_booking(b,u,bookdate,0,1,'Подменённый арендатор');
 IF NOT EXISTS(SELECT 1 FROM public.hockey_booking WHERE id_booking=b AND id_account=u AND tenant='Тестов Иван Иванович')
 THEN RAISE EXCEPTION 'Booking owner identity not enforced'; END IF;
 rejected:=false;
 BEGIN PERFORM public.hockey_change_booking(u,b,'edit','Другой арендатор'); EXCEPTION WHEN raise_exception THEN rejected:=true; END;
 IF NOT rejected THEN RAISE EXCEPTION 'Customer can edit tenant'; END IF;
 rejected:=false;
 BEGIN PERFORM public.hockey_change_booking(admin_id,b,'edit','Другой арендатор',100::numeric); EXCEPTION WHEN raise_exception THEN rejected:=true; END;
 IF NOT rejected THEN RAISE EXCEPTION 'Administrator can edit tenant'; END IF;
 rejected:=false;
 BEGIN PERFORM public.hockey_change_booking(u,b,'receive'); EXCEPTION WHEN raise_exception THEN rejected:=true; END;
 IF NOT rejected THEN RAISE EXCEPTION 'Customer receipt operation accepted'; END IF;
 rejected:=false;
 BEGIN PERFORM public.hockey_change_booking(other_user,b,'cancel'); EXCEPTION WHEN raise_exception THEN rejected:=true; END;
 IF NOT rejected THEN RAISE EXCEPTION 'Other account can cancel booking'; END IF;
 PERFORM public.hockey_change_booking(admin_id,b,'edit',NULL,1234.56);
 IF NOT EXISTS(SELECT 1 FROM public.hockey_order_report WHERE id_booking=b AND price=1234.56 AND tenant='Тестов Иван Иванович')
 THEN RAISE EXCEPTION 'Administrator price edit failed'; END IF;
 PERFORM public.hockey_change_booking(manager_id,b,'confirm');
 PERFORM public.hockey_change_booking(u,b,'cancel');
 IF (SELECT status FROM public.hockey_booking WHERE id_booking=b) IS DISTINCT FROM 'Отменён'
 THEN RAISE EXCEPTION 'Cancellation failed'; END IF;
 RAISE NOTICE 'Verified contacts and immutable booking owner checks: PASS';
END $$;
ROLLBACK;
