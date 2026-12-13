-- После 00_start.sql. Представление создаётся один раз; опыты с тегами и статусом откатываются.
SET search_path TO lab04_popov, pg_catalog;

-- Q01. Реестр: одна строка на бронь, всего 8.
SELECT b.id_booking, concat_ws(' ',e.surname,e.first_name,e.patronymic) AS full_name,
       r.room_code,b.time_of_start,b.time_of_end,b.status
FROM booking b JOIN employee e ON e.id_employee=b.id_employee
JOIN conversation_room r ON r.id_conversation_room=b.id_conversation_room
ORDER BY b.id_booking;

-- Q02. Все сотрудники, включая не создававших броней. Прогноз: 3, 3, 2, 0.
SELECT e.id_employee,e.surname,count(b.id_booking) AS bookings
FROM employee e LEFT JOIN booking b ON b.id_employee=e.id_employee
GROUP BY e.id_employee,e.surname ORDER BY e.id_employee;

-- Q03. Статус в ON сохраняет все четыре комнаты, включая 40.
SELECT r.id_conversation_room,r.room_code,count(b.id_booking) AS confirmed
FROM conversation_room r LEFT JOIN booking b
 ON b.id_conversation_room=r.id_conversation_room AND b.status='подтверждено'
GROUP BY r.id_conversation_room,r.room_code ORDER BY r.id_conversation_room;

-- Q04. Статус в WHERE исключает комнаты без подтверждений.
SELECT r.id_conversation_room,r.room_code,count(b.id_booking) AS confirmed
FROM conversation_room r LEFT JOIN booking b ON b.id_conversation_room=r.id_conversation_room
WHERE b.status='подтверждено'
GROUP BY r.id_conversation_room,r.room_code ORDER BY r.id_conversation_room;

-- Q05. Четыре брони и два тега одной комнаты дают восемь пар вместо четырёх событий.
BEGIN;
-- Обычная таблица внутри BEGIN: ROLLBACK отменит и её создание, и вставки.
CREATE TABLE room_tag (
 id_conversation_room integer REFERENCES conversation_room(id_conversation_room),
 tag text, PRIMARY KEY (id_conversation_room,tag)
);
INSERT INTO room_tag VALUES (10,'Экран'),(10,'Доска');
SELECT b.id_booking,t.tag FROM booking b JOIN room_tag t USING (id_conversation_room)
WHERE b.id_conversation_room=10 ORDER BY b.id_booking,t.tag;
SELECT count(b.id_booking) AS wrong_count FROM booking b JOIN room_tag t USING (id_conversation_room)
WHERE b.id_conversation_room=10;
-- Сначала получаем по одной строке на комнату в каждом дочернем наборе.
SELECT r.id_conversation_room,coalesce(b.n,0) AS bookings,coalesce(t.n,0) AS tags
FROM conversation_room r
LEFT JOIN (SELECT id_conversation_room,count(*) AS n FROM booking GROUP BY id_conversation_room) b
 ON b.id_conversation_room=r.id_conversation_room
LEFT JOIN (SELECT id_conversation_room,count(*) AS n FROM room_tag GROUP BY id_conversation_room) t
 ON t.id_conversation_room=r.id_conversation_room
ORDER BY r.id_conversation_room;
ROLLBACK;

-- Q06. Кто хотя бы раз подтвердил бронь? Одна строка на автора (1, 2).
SELECT e.id_employee,e.surname FROM employee e
WHERE EXISTS (SELECT 1 FROM booking b WHERE b.id_employee=e.id_employee AND b.status='подтверждено')
ORDER BY e.id_employee;

-- Q07. Кто не оформлял ни одной брони? Сотрудник 4.
SELECT e.id_employee,e.surname FROM employee e
WHERE NOT EXISTS (SELECT 1 FROM booking b WHERE b.id_employee=e.id_employee)
ORDER BY e.id_employee;

-- Q08. Вместимость выше среднего: 20 и 40.
SELECT round(avg(capacity),1) AS average_capacity FROM conversation_room;
SELECT id_conversation_room,capacity FROM conversation_room
WHERE capacity > (SELECT avg(capacity) FROM conversation_room) ORDER BY id_conversation_room;

-- Q09.1. Сотрудники с бронями по дате начала: 12 и 13 октября, UNION.
SELECT id_employee FROM booking WHERE time_of_start >= '2026-10-12' AND time_of_start < '2026-10-13'
UNION
SELECT id_employee FROM booking WHERE time_of_start >= '2026-10-13' AND time_of_start < '2026-10-14'
ORDER BY id_employee;

-- Q09.2. Сотрудники с бронями по дате начала: 12 и 13 октября, INTERSECT.
SELECT id_employee FROM booking WHERE time_of_start >= '2026-10-12' AND time_of_start < '2026-10-13'
INTERSECT
SELECT id_employee FROM booking WHERE time_of_start >= '2026-10-13' AND time_of_start < '2026-10-14'
ORDER BY id_employee;

-- Q09.3. Сотрудники с бронями по дате начала: 12 и 13 октября, EXCEPT.
SELECT id_employee FROM booking WHERE time_of_start >= '2026-10-12' AND time_of_start < '2026-10-13'
EXCEPT
SELECT id_employee FROM booking WHERE time_of_start >= '2026-10-13' AND time_of_start < '2026-10-14'
ORDER BY id_employee;

-- Q09.4. Сотрудники с бронями по дате начала: 12 и 13 октября, UNION ALL.
SELECT id_employee FROM booking WHERE time_of_start >= '2026-10-12' AND time_of_start < '2026-10-13'
UNION ALL
SELECT id_employee FROM booking WHERE time_of_start >= '2026-10-13' AND time_of_start < '2026-10-14'
ORDER BY id_employee;

-- Q10. Явные столбцы, сортировка только при чтении.
CREATE OR REPLACE VIEW lab04_popov.booking_report
 (id_booking,full_name,room_code,time_of_start,time_of_end,status) AS
SELECT b.id_booking, concat_ws(' ',e.surname,e.first_name,e.patronymic) AS full_name,
       r.room_code,b.time_of_start,b.time_of_end,b.status
FROM booking b JOIN employee e ON e.id_employee=b.id_employee
JOIN conversation_room r ON r.id_conversation_room=b.id_conversation_room;
SELECT * FROM booking_report ORDER BY id_booking;

-- Q11. Внутри транзакции статус изменится и в представлении. Откат вернёт исходный.
BEGIN;
SELECT id_booking,status FROM booking_report WHERE id_booking=103;
UPDATE booking SET status='отменено' WHERE id_booking=103 AND status='создано'
RETURNING id_booking,status;
SELECT id_booking,status FROM booking_report WHERE id_booking=103;
ROLLBACK;
SELECT id_booking,status FROM booking_report WHERE id_booking=103;

-- Q12. NULL и NOT IN. В первом запросе нет строк, во втором — UNKNOWN (NULL).
SELECT 1 AS result WHERE 1 NOT IN (2,NULL);
SELECT 1 NOT IN (2,NULL) AS predicate;
SELECT is_nullable FROM information_schema.columns
WHERE table_schema='lab04_popov' AND table_name='booking' AND column_name='id_employee';
RESET search_path;
