-- После 00_start.sql. Выполнить в одной сессии. Откат удалит временную выборку.
BEGIN;
SET LOCAL search_path TO lab04_popov, pg_catalog;
-- В ЛР 4 нет topic. Только для Q03 и Q12 воспроизводим учебное поле
-- по образцу ПР05–06: нет темы у 102, 104 и 106. Постоянные таблицы не меняются.
CREATE TEMP TABLE booking_demo (booking_id integer PRIMARY KEY, topic text);
INSERT INTO booking_demo VALUES
 (101,'Планирование'), (102,NULL), (103,'Инструктаж'), (104,NULL),
 (105,'Совещание'), (106,NULL), (107,'Обучение'), (108,'Обсуждение');

-- Q01. Какие комнаты вмещают от восьми человек? Ожидаются 20, 40.
SELECT id_conversation_room, room_code, capacity FROM conversation_room
WHERE capacity >= 8 ORDER BY capacity, id_conversation_room;

-- Q02. Какие подтверждённые брони начинаются 12 октября? 101, 102, 104.
SELECT id_booking, time_of_start FROM booking
WHERE status = 'подтверждено' AND time_of_start >= '2026-10-12'
  AND time_of_start < '2026-10-13' ORDER BY time_of_start, id_booking;

-- Q03. Какие брони без темы? IS NULL: 102, 104, 106; сравнение с NULL: 0 строк.
SELECT booking_id FROM booking_demo WHERE topic IS NULL ORDER BY booking_id;
SELECT booking_id FROM booking_demo WHERE topic = NULL ORDER BY booking_id;
-- Аналог для исходной модели: у кого не указано отчество?
SELECT id_employee, surname FROM employee WHERE patronymic IS NULL ORDER BY id_employee;

-- Q04. Какие созданные или подтверждённые брони у сотрудника 1? 101, 104.
SELECT id_booking, status FROM booking
WHERE id_employee = 1 AND (status = 'создано' OR status = 'подтверждено')
ORDER BY id_booking;

-- Q05. Какие три брони начинаются первыми в расписании?
SELECT id_booking, time_of_start FROM booking ORDER BY time_of_start, id_booking LIMIT 3;

-- Q06. Какие коды начинаются с кириллической «А-»?
SELECT id_conversation_room, room_code FROM conversation_room
WHERE room_code LIKE 'А-%' ORDER BY id_conversation_room;

-- Q07. Кто создавал брони и сколько строк остаётся без повторов?
SELECT id_employee FROM booking ORDER BY id_employee, id_booking;
SELECT DISTINCT id_employee FROM booking ORDER BY id_employee;
SELECT count(*) AS all_rows, count(DISTINCT id_employee) AS authors FROM booking;

-- Q08. Что пересекает 10:00–11:00 и какие из этих броней подтверждены?
-- Прогноз: 102, 103, 108; после фильтра только 102.
SELECT id_booking, status FROM booking
WHERE time_of_start < '2026-10-12 11:00' AND time_of_end > '2026-10-12 10:00'
ORDER BY id_booking;
SELECT id_booking FROM booking
WHERE time_of_start < '2026-10-12 11:00' AND time_of_end > '2026-10-12 10:00'
  AND status = 'подтверждено' ORDER BY id_booking;

-- Q09. Сколько броней в каждом состоянии?
SELECT status, count(*) AS bookings FROM booking GROUP BY status ORDER BY status;

-- Q10. Сколько броней создал каждый сотрудник с бронированиями?
SELECT id_employee, count(*) AS bookings FROM booking GROUP BY id_employee ORDER BY id_employee;

-- Q11. У каких комнат минимум две подтверждённые брони? Комната 10, две.
SELECT id_conversation_room, count(*) AS confirmed FROM booking
WHERE status = 'подтверждено' GROUP BY id_conversation_room
HAVING count(*) >= 2 ORDER BY id_conversation_room;

-- Q12. У скольких броней есть тема? И сколько сотрудников с отчеством?
SELECT count(*) AS total, count(topic) AS with_topic FROM booking_demo;
SELECT count(*) AS total, count(patronymic) AS with_patronymic FROM employee;

-- Q13. Какова общая и средняя длительность подтверждённых встреч, ч?
SELECT round(sum(extract(epoch FROM (time_of_end-time_of_start))/3600.0),3) AS total_h,
       round(avg(extract(epoch FROM (time_of_end-time_of_start))/3600.0),3) AS avg_h
FROM booking WHERE status='подтверждено';

-- Q14. Сколько броней и часов у сотрудника 999? Ноль строк, исходная SUM — NULL.
SELECT count(*) AS bookings, sum(extract(epoch FROM (time_of_end-time_of_start))/3600.0) AS raw_h,
       coalesce(sum(extract(epoch FROM (time_of_end-time_of_start))/3600.0),0) AS occupied_h
FROM booking WHERE id_employee=999;
ROLLBACK;
