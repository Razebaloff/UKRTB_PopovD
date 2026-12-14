-- После migration_12_13.sql. Опыты по одному, одна сессия; при ожидаемом отказе отдельно ROLLBACK.
SET search_path TO lab04_popov, pg_catalog;

-- T01. Офис без комнат допустим. Ожидается 0 комнат.
BEGIN;
INSERT INTO office VALUES (2);
SELECT o.office_id,count(r.id_conversation_room) AS rooms FROM office o
LEFT JOIN conversation_room r ON r.office_id=o.office_id WHERE o.office_id=2 GROUP BY o.office_id;
ROLLBACK;

-- T02. Комната без офиса. Ожидается 23502 по office_id.
BEGIN;
INSERT INTO conversation_room (id_conversation_room,id_organization,capacity,room_code) VALUES (90,1,6,'Т-90');
ROLLBACK;

-- T03. У брони 101 может быть 0 приглашённых.
BEGIN;
SELECT b.id_booking,count(i.id_employee) AS guests FROM booking b
LEFT JOIN invitation i ON i.id_booking=b.id_booking WHERE b.id_booking=101 GROUP BY b.id_booking;
ROLLBACK;

-- T04. Офис 2, код А-101: успешно, то же обозначение уже есть в офисе 1.
BEGIN;
INSERT INTO office VALUES (2);
INSERT INTO conversation_room (id_conversation_room,id_organization,capacity,room_code,office_id)
VALUES (90,1,6,'А-101',2);
SELECT id_conversation_room,office_id,room_code FROM conversation_room WHERE room_code='А-101' ORDER BY office_id;
ROLLBACK;

-- T05. Тот же код в офисе 1. Ожидается 23505, uq_office_room_code.
BEGIN;
INSERT INTO conversation_room (id_conversation_room,id_organization,capacity,room_code,office_id)
VALUES (90,1,6,'А-101',1);
ROLLBACK;

-- T06. Организатор 1 также приглашён. Ответ по умолчанию, затем принятие и отказ другого участника.
BEGIN;
INSERT INTO invitation (id_booking,id_employee) VALUES (101,1) RETURNING *;
UPDATE invitation SET response='принято' WHERE id_booking=101 AND id_employee=1 RETURNING *;
INSERT INTO invitation VALUES (101,3,'отклонено') RETURNING *;
ROLLBACK;

-- T07. Повтор пары (101,3) при ином ответе. Ожидается 23505, pk_invitation.
BEGIN;
INSERT INTO invitation VALUES (101,3,'ожидается');
INSERT INTO invitation VALUES (101,3,'принято');
ROLLBACK;

-- T08. Сотрудник 999 отсутствует. Ожидается 23503, fk_invitation_employee.
BEGIN;
INSERT INTO invitation (id_booking,id_employee) VALUES (101,999);
ROLLBACK;

-- T09. Ответ вне домена. Ожидается 23514, ck_invitation_response.
BEGIN;
INSERT INTO invitation VALUES (101,3,'неизвестно');
ROLLBACK;

-- T10. Вывод комнаты 10 из использования не меняет историю: четыре брони. Защищённая вставка даст 0 строк.
BEGIN;
UPDATE conversation_room SET is_active=false WHERE id_conversation_room=10 RETURNING id_conversation_room,is_active;
SELECT id_booking,id_conversation_room,status FROM booking WHERE id_conversation_room=10 ORDER BY id_booking;
INSERT INTO booking (id_booking,id_organization,id_employee,id_conversation_room,time_of_start,time_of_end)
SELECT 9001,id_organization,1,id_conversation_room,'2026-10-15 09:00','2026-10-15 10:00'
FROM conversation_room WHERE id_conversation_room=10 AND is_active=true RETURNING id_booking;
ROLLBACK;

-- T11. Офис 999 отсутствует. Ожидается 23503, fk_room_office.
BEGIN;
UPDATE conversation_room SET office_id=999 WHERE id_conversation_room=10;
ROLLBACK;

-- T12. Брони 999 нет. Ожидается 23503, fk_invitation_booking.
BEGIN;
INSERT INTO invitation (id_booking,id_employee) VALUES (999,1);
ROLLBACK;

-- T13. Одного флага недостаточно: обычная вставка в неактивную комнату пройдёт. Откат обязателен.
BEGIN;
UPDATE conversation_room SET is_active=false WHERE id_conversation_room=10;
INSERT INTO booking (id_booking,id_organization,id_employee,id_conversation_room,time_of_start,time_of_end)
VALUES (9001,1,1,10,'2026-10-15 09:00','2026-10-15 10:00') RETURNING id_booking;
ROLLBACK;

-- T14. После откатов остаются только офис 1, четыре комнаты, восемь броней, ноль приглашений.
SELECT (SELECT count(*) FROM office) AS offices,(SELECT count(*) FROM conversation_room) AS rooms,
       (SELECT count(*) FROM booking) AS bookings,(SELECT count(*) FROM invitation) AS invitations;
SELECT id_booking,id_conversation_room FROM booking WHERE id_booking=101;
SELECT count(*) AS inactive FROM conversation_room WHERE NOT is_active;
RESET search_path;
