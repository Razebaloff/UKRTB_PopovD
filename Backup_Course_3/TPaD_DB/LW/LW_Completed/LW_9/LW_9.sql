-- Запуск после 00_start.sql в одной сессии. Выполнять по блокам.
-- В T05 и T07 ошибочную команду и ROLLBACK выполнить отдельно.
SET search_path TO lab04_popov, pg_catalog;
-- T00. До опытов: 3/4/4/8, 103 создано, 106 отменено.
SELECT (SELECT count(*) FROM organization) AS organizations,
       (SELECT count(*) FROM employee) AS employees,
       (SELECT count(*) FROM conversation_room) AS rooms,
       (SELECT count(*) FROM booking) AS bookings;
SELECT id_booking,status FROM booking WHERE id_booking IN (103,106) ORDER BY id_booking;
-- T01. По одной вставке; у 9001 ожидается статус «создано».
BEGIN;
INSERT INTO employee (id_employee,id_organization,post,surname,first_name)
VALUES (90,1,'Инженер','Соколов','Илья') RETURNING id_employee, surname;
INSERT INTO conversation_room VALUES (90,1,8,'А-090') RETURNING id_conversation_room, room_code;
INSERT INTO booking (id_booking,id_organization,id_employee,id_conversation_room,time_of_start,time_of_end)
VALUES (9001,1,90,90,'2026-10-14 09:00','2026-10-14 10:00')
RETURNING id_booking,id_employee,id_conversation_room,status;
ROLLBACK;

-- T02. Отменить только созданную бронь; сначала 1 строка, при повторе 0.
BEGIN;
SELECT id_booking,status FROM booking WHERE id_booking=103 AND status='создано';
UPDATE booking SET status='отменено' WHERE id_booking=103 AND status='создано'
RETURNING id_booking,status;
SELECT id_booking,status FROM booking WHERE id_booking=103 AND status='создано';
UPDATE booking SET status='отменено' WHERE id_booking=103 AND status='создано'
RETURNING id_booking,status;
SELECT id_booking,status FROM booking WHERE id_booking=103;
ROLLBACK;

-- T03. Нет комнаты 999: ожидается UPDATE 0 без ошибки.
BEGIN;
SELECT id_conversation_room,capacity FROM conversation_room WHERE id_conversation_room=999;
UPDATE conversation_room SET capacity=12 WHERE id_conversation_room=999
RETURNING id_conversation_room,capacity;
ROLLBACK;

-- T04. У комнаты 20 изменить 10 мест на 12. Ожидается 1 строка.
BEGIN;
SELECT id_conversation_room,capacity FROM conversation_room WHERE id_conversation_room=20;
UPDATE conversation_room SET capacity=12 WHERE id_conversation_room=20
RETURNING id_conversation_room,capacity;
SELECT id_conversation_room,capacity FROM conversation_room WHERE id_conversation_room=20;
ROLLBACK;

-- T05. Ожидается 23514, ck_room_capacity. После отказа отдельно ROLLBACK.
BEGIN;
SELECT id_conversation_room,capacity FROM conversation_room WHERE id_conversation_room=20;
UPDATE conversation_room SET capacity=0 WHERE id_conversation_room=20
RETURNING id_conversation_room,capacity;
ROLLBACK;

-- T06. Комната 90 свободна. Удалится ровно 1 строка.
BEGIN;
INSERT INTO conversation_room VALUES (90,1,8,'А-090') RETURNING id_conversation_room;
SELECT id_conversation_room,room_code FROM conversation_room WHERE id_conversation_room=90;
DELETE FROM conversation_room WHERE id_conversation_room=90 RETURNING id_conversation_room,room_code;
ROLLBACK;

-- T07. На комнату 10 ссылаются 4 брони. Ожидается 23503, fk_booking_room.
BEGIN;
SELECT id_booking FROM booking WHERE id_conversation_room=10 ORDER BY id_booking;
SELECT id_conversation_room,room_code FROM conversation_room WHERE id_conversation_room=10;
DELETE FROM conversation_room WHERE id_conversation_room=10 RETURNING id_conversation_room;
ROLLBACK;

-- T08. Сверка после всех откатов. Те же значения, тестовые строки отсутствуют.
SELECT (SELECT count(*) FROM organization) AS organizations,
       (SELECT count(*) FROM employee) AS employees,
       (SELECT count(*) FROM conversation_room) AS rooms,
       (SELECT count(*) FROM booking) AS bookings;
SELECT id_booking,status FROM booking WHERE id_booking IN (103,106) ORDER BY id_booking;
SELECT id_conversation_room,capacity FROM conversation_room WHERE id_conversation_room IN (10,20,90)
ORDER BY id_conversation_room;
SELECT count(*) AS temporary_employees FROM employee WHERE id_employee=90;
SELECT count(*) AS temporary_bookings FROM booking WHERE id_booking=9001;
RESET search_path;
