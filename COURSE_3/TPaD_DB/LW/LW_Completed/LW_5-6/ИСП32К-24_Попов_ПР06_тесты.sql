-- Выполняйте по одному опыту в одной сессии, в режиме автокоммита.
-- BEGIN, ожидаемый отказ и последующий ROLLBACK выполняйте отдельно в Query Tool.
-- Сначала выполните 01_DDL.sql и 02_seed.sql в новой БД; проверка структуры: 03_verify.sql.
SELECT current_database() AS database_name, current_user AS user_name, version() AS server_version;
SELECT 'organization' AS relation, count(*) AS rows FROM lab04_popov.organization
UNION ALL
SELECT 'employee' AS relation, count(*) AS rows FROM lab04_popov.employee
UNION ALL
SELECT 'conversation_room' AS relation, count(*) AS rows FROM lab04_popov.conversation_room
UNION ALL
SELECT 'booking' AS relation, count(*) AS rows FROM lab04_popov.booking
ORDER BY relation;

-- 06.1 | Прогноз: Корректная бронь 9001: DEFAULT «создано», временно 9 броней.
BEGIN;
INSERT INTO lab04_popov.booking
    (id_booking, id_organization, id_employee, id_conversation_room, time_of_start, time_of_end)
VALUES (9001, 1, 1, 40, '2026-10-14 09:00', '2026-10-14 10:00');
SELECT id_booking, id_employee, id_conversation_room, status
FROM lab04_popov.booking WHERE id_booking = 9001;
SELECT COUNT(*) AS booking_count FROM lab04_popov.booking;
-- Откат выполнить отдельной командой.
ROLLBACK;
SELECT COUNT(*) AS room_count FROM lab04_popov.conversation_room;
SELECT COUNT(*) AS booking_count FROM lab04_popov.booking;
SELECT COUNT(*) AS test_rows FROM lab04_popov.booking
WHERE id_booking BETWEEN 9001 AND 9009;

-- 06.2 | Прогноз: Повтор PK брони 101. SQLSTATE 23505.
BEGIN;
-- Выполнить отдельно: ожидаемый отказ.
INSERT INTO lab04_popov.booking
    (id_booking, id_organization, id_employee, id_conversation_room, time_of_start, time_of_end)
VALUES (101, 1, 1, 40, '2026-10-14 09:00', '2026-10-14 10:00');
-- Откат выполнить отдельной командой.
ROLLBACK;
SELECT COUNT(*) AS room_count FROM lab04_popov.conversation_room;
SELECT COUNT(*) AS booking_count FROM lab04_popov.booking;
SELECT COUNT(*) AS test_rows FROM lab04_popov.booking
WHERE id_booking BETWEEN 9001 AND 9009;

-- 06.3 | Прогноз: Комната 9002: повтор кода А-101 при новом PK. SQLSTATE 23505.
BEGIN;
-- Выполнить отдельно: ожидаемый отказ.
INSERT INTO lab04_popov.conversation_room (id_conversation_room, id_organization, room_code, capacity)
VALUES (9002, 1, 'А-101', 5);
-- Откат выполнить отдельной командой.
ROLLBACK;
SELECT COUNT(*) AS room_count FROM lab04_popov.conversation_room;
SELECT COUNT(*) AS booking_count FROM lab04_popov.booking;
SELECT COUNT(*) AS test_rows FROM lab04_popov.booking
WHERE id_booking BETWEEN 9001 AND 9009;

-- 06.4 | Прогноз: Комната 9003: room_code = NULL. SQLSTATE 23502.
BEGIN;
-- Выполнить отдельно: ожидаемый отказ.
INSERT INTO lab04_popov.conversation_room (id_conversation_room, id_organization, room_code, capacity)
VALUES (9003, 1, NULL, 5);
-- Откат выполнить отдельной командой.
ROLLBACK;
SELECT COUNT(*) AS room_count FROM lab04_popov.conversation_room;
SELECT COUNT(*) AS booking_count FROM lab04_popov.booking;
SELECT COUNT(*) AS test_rows FROM lab04_popov.booking
WHERE id_booking BETWEEN 9001 AND 9009;

-- 06.5 | Прогноз: Комната 9004: capacity = −1. SQLSTATE 23514.
BEGIN;
-- Выполнить отдельно: ожидаемый отказ.
INSERT INTO lab04_popov.conversation_room (id_conversation_room, id_organization, room_code, capacity)
VALUES (9004, 1, 'TEST-9004', -1);
-- Откат выполнить отдельной командой.
ROLLBACK;
SELECT COUNT(*) AS room_count FROM lab04_popov.conversation_room;
SELECT COUNT(*) AS booking_count FROM lab04_popov.booking;
SELECT COUNT(*) AS test_rows FROM lab04_popov.booking
WHERE id_booking BETWEEN 9001 AND 9009;

-- 06.6 | Прогноз: Бронь 9005: окончание раньше начала. SQLSTATE 23514.
BEGIN;
-- Выполнить отдельно: ожидаемый отказ.
INSERT INTO lab04_popov.booking
    (id_booking, id_organization, id_employee, id_conversation_room, time_of_start, time_of_end)
VALUES (9005, 1, 1, 40, '2026-10-14 10:00', '2026-10-14 09:00');
-- Откат выполнить отдельной командой.
ROLLBACK;
SELECT COUNT(*) AS room_count FROM lab04_popov.conversation_room;
SELECT COUNT(*) AS booking_count FROM lab04_popov.booking;
SELECT COUNT(*) AS test_rows FROM lab04_popov.booking
WHERE id_booking BETWEEN 9001 AND 9009;

-- 06.7 | Прогноз: Бронь 9006: сотрудника 999 нет. SQLSTATE 23503.
BEGIN;
-- Выполнить отдельно: ожидаемый отказ.
INSERT INTO lab04_popov.booking
    (id_booking, id_organization, id_employee, id_conversation_room, time_of_start, time_of_end)
VALUES (9006, 1, 999, 40, '2026-10-14 09:00', '2026-10-14 10:00');
-- Откат выполнить отдельной командой.
ROLLBACK;
SELECT COUNT(*) AS room_count FROM lab04_popov.conversation_room;
SELECT COUNT(*) AS booking_count FROM lab04_popov.booking;
SELECT COUNT(*) AS test_rows FROM lab04_popov.booking
WHERE id_booking BETWEEN 9001 AND 9009;

-- 06.8 | Прогноз: Удаление используемой комнаты 10: отказ. SQLSTATE 23503.
BEGIN;
-- Выполнить отдельно: ожидаемый отказ.
DELETE FROM lab04_popov.conversation_room WHERE id_conversation_room = 10;
-- Откат выполнить отдельной командой.
ROLLBACK;
SELECT COUNT(*) AS room_count FROM lab04_popov.conversation_room;
SELECT COUNT(*) AS booking_count FROM lab04_popov.booking;
SELECT COUNT(*) AS test_rows FROM lab04_popov.booking
WHERE id_booking BETWEEN 9001 AND 9009;

-- 06.9 | Прогноз: Брони 101 и 9007 пересекутся; вставка пройдёт.
SELECT id_booking, id_conversation_room, time_of_start, time_of_end, status
FROM lab04_popov.booking WHERE id_booking = 101;
BEGIN;
INSERT INTO lab04_popov.booking
    (id_booking, id_organization, id_employee, id_conversation_room, time_of_start, time_of_end, status)
VALUES (9007, 1, 3, 10, '2026-10-12 09:30', '2026-10-12 09:45',
        'подтверждено');
SELECT id_booking, id_conversation_room, time_of_start, time_of_end, status
FROM lab04_popov.booking WHERE id_booking IN (101, 9007)
ORDER BY id_booking;
-- Откат выполнить отдельной командой.
ROLLBACK;

-- 06.10 | Прогноз: Один CHECK: NULL разрешён, is_missing = true.
BEGIN;
CREATE TEMP TABLE capacity_check_demo (
    id integer PRIMARY KEY,
    capacity integer,
    CONSTRAINT ck_demo_positive CHECK (capacity > 0)
);
INSERT INTO capacity_check_demo VALUES (1, NULL);
SELECT id, capacity, capacity IS NULL AS is_missing FROM capacity_check_demo;
-- Откат выполнить отдельной командой.
ROLLBACK;

-- 06.11 | Прогноз: CHECK + NOT NULL: NULL отклоняется. SQLSTATE 23502.
BEGIN;
CREATE TEMP TABLE capacity_check_demo (
    id integer PRIMARY KEY,
    capacity integer NOT NULL,
    CONSTRAINT ck_demo_positive CHECK (capacity > 0)
);
-- Выполнить отдельно: ожидаемый отказ.
INSERT INTO capacity_check_demo VALUES (1, NULL);
-- Откат выполнить отдельной командой.
ROLLBACK;

-- Исходные количества после всех откатов:
SELECT 'organization' AS relation, count(*) AS rows FROM lab04_popov.organization
UNION ALL
SELECT 'employee' AS relation, count(*) AS rows FROM lab04_popov.employee
UNION ALL
SELECT 'conversation_room' AS relation, count(*) AS rows FROM lab04_popov.conversation_room
UNION ALL
SELECT 'booking' AS relation, count(*) AS rows FROM lab04_popov.booking
ORDER BY relation;
