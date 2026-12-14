-- ЛР № 4. Создание схемы базы данных средствами SQL DDL.
-- PostgreSQL 15+. Выполнять только в собственной учебной БД.
-- Повторный запуск пересоздаёт только четыре таблицы данной ЛР.
BEGIN;
CREATE SCHEMA IF NOT EXISTS lab04_popov;
SET LOCAL search_path TO lab04_popov, pg_catalog;

DROP TABLE IF EXISTS lab04_popov.booking;
DROP TABLE IF EXISTS lab04_popov.conversation_room;
DROP TABLE IF EXISTS lab04_popov.employee;
DROP TABLE IF EXISTS lab04_popov.organization;

CREATE TABLE organization (
    id_organization integer CONSTRAINT pk_organization PRIMARY KEY,
    first_name text NOT NULL,
    legal_address text NOT NULL
);

CREATE TABLE employee (
    id_employee integer CONSTRAINT pk_employee PRIMARY KEY,
    id_organization integer NOT NULL,
    post text NOT NULL,
    surname text NOT NULL,
    first_name text NOT NULL,
    patronymic text,
    CONSTRAINT fk_employee_organization FOREIGN KEY (id_organization)
        REFERENCES organization (id_organization) ON DELETE RESTRICT
);

CREATE TABLE conversation_room (
    id_conversation_room integer CONSTRAINT pk_conversation_room PRIMARY KEY,
    id_organization integer NOT NULL,
    capacity integer NOT NULL,
    room_code text NOT NULL,
    CONSTRAINT fk_room_organization FOREIGN KEY (id_organization)
        REFERENCES organization (id_organization) ON DELETE RESTRICT,
    CONSTRAINT uq_room_code UNIQUE (room_code),
    CONSTRAINT ck_room_capacity CHECK (capacity > 0)
);

CREATE TABLE booking (
    id_booking integer CONSTRAINT pk_booking PRIMARY KEY,
    id_organization integer NOT NULL,
    id_employee integer NOT NULL,
    id_conversation_room integer NOT NULL,
    status text NOT NULL DEFAULT 'создано',
    time_of_start timestamp NOT NULL,
    time_of_end timestamp NOT NULL,
    CONSTRAINT fk_booking_organization FOREIGN KEY (id_organization)
        REFERENCES organization (id_organization) ON DELETE RESTRICT,
    CONSTRAINT fk_booking_employee FOREIGN KEY (id_employee)
        REFERENCES employee (id_employee) ON DELETE RESTRICT,
    CONSTRAINT fk_booking_room FOREIGN KEY (id_conversation_room)
        REFERENCES conversation_room (id_conversation_room) ON DELETE RESTRICT,
    CONSTRAINT ck_booking_status CHECK (status IN ('создано', 'подтверждено', 'отменено')),
    CONSTRAINT ck_booking_time CHECK (time_of_end > time_of_start)
);

-- Бизнес-правила, не реализованные обычным CHECK строки:
-- 1. Подтверждённые бронирования одной комнаты не пересекаются.
-- 2. Сотрудник и комната бронирования относятся к указанной организации.
-- 3. Отменённые бронирования сохраняются в истории (смена статуса, не DELETE).
-- Для этих правил необходим отдельный механизм контроля.

-- Задание 3. По две согласованные строки в каждой таблице.
INSERT INTO organization VALUES
    (1, 'Альфа', 'Уфа, Учебная улица, 1'),
    (2, 'Бета', 'Уфа, Учебная улица, 2');
INSERT INTO employee VALUES
    (1, 1, 'Менеджер', 'Иванов', 'Иван', 'Иванович'),
    (2, 2, 'Специалист', 'Петрова', 'Анна', NULL);
INSERT INTO conversation_room VALUES
    (10, 1, 8, 'А-101'),
    (20, 2, 12, 'Б-201');
INSERT INTO booking
    (id_booking, id_organization, id_employee, id_conversation_room,
     time_of_start, time_of_end)
VALUES (100, 1, 1, 10, '2026-10-05 10:00', '2026-10-05 11:00');
INSERT INTO booking VALUES
    (200, 2, 2, 20, 'отменено', '2026-10-05 12:00', '2026-10-05 13:00');
COMMIT;

-- Проверка версии и структуры (сохранить результат в отчёт).
SELECT version() AS postgresql_version;
SELECT table_name, ordinal_position, column_name, data_type, is_nullable, column_default
FROM information_schema.columns WHERE table_schema = 'lab04_popov'
ORDER BY table_name, ordinal_position;
SELECT c.relname AS table_name, con.conname AS constraint_name,
       pg_get_constraintdef(con.oid) AS definition
FROM pg_constraint con
JOIN pg_class c ON c.oid = con.conrelid
JOIN pg_namespace n ON n.oid = c.relnamespace
WHERE n.nspname = 'lab04_popov'
ORDER BY c.relname, con.conname;

-- Проверки: вложенный блок EXCEPTION автоматически откатывает ошибочный оператор.
-- Если запрещённый оператор неожиданно успешен, искусственная ошибка откатит его.
BEGIN;
SET LOCAL search_path TO lab04_popov, pg_catalog;
DROP TABLE IF EXISTS pg_temp.lw4_results;
CREATE TEMP TABLE lw4_results (
    test_no integer, action text, expected text, actual text,
    constraint_name text, message text, passed boolean
) ON COMMIT PRESERVE ROWS;

INSERT INTO lw4_results
SELECT 1, 'Корректные родительские и дочерние записи', '2 строки в каждой таблице; DEFAULT создано',
       format('organization=%s, employee=%s, room=%s, booking=%s, status=%s',
           (SELECT count(*) FROM organization), (SELECT count(*) FROM employee),
           (SELECT count(*) FROM conversation_room), (SELECT count(*) FROM booking),
           (SELECT status FROM booking WHERE id_booking = 100)),
       'PK/FK/DEFAULT', 'Согласованные данные сохранены',
       (SELECT count(*) = 2 FROM organization)
       AND (SELECT count(*) = 2 FROM employee)
       AND (SELECT count(*) = 2 FROM conversation_room)
       AND (SELECT count(*) = 2 FROM booking)
       AND (SELECT status = 'создано' FROM booking WHERE id_booking = 100);

DO $$
DECLARE
    t record;
    actual_state text;
    actual_constraint text;
    actual_message text;
BEGIN
    FOR t IN SELECT * FROM (VALUES
        (2, 'Дубликат PK', '23505', 'pk_organization',
            $sql$INSERT INTO organization VALUES (1, 'Дубликат', 'Адрес')$sql$),
        (3, 'Пропуск обязательного имени', '23502', '',
            $sql$INSERT INTO organization (id_organization, legal_address) VALUES (3, 'Адрес')$sql$),
        (4, 'Отрицательная вместимость', '23514', 'ck_room_capacity',
            $sql$INSERT INTO conversation_room VALUES (30, 1, -1, 'А-103')$sql$),
        (5, 'Несуществующая организация', '23503', 'fk_employee_organization',
            $sql$INSERT INTO employee VALUES (3, 999, 'Специалист', 'Сидоров', 'Олег', NULL)$sql$),
        (6, 'Удаление используемой организации', '23503', '',
            $sql$DELETE FROM organization WHERE id_organization = 1$sql$),
        (7, 'Дубликат кода комнаты', '23505', 'uq_room_code',
            $sql$INSERT INTO conversation_room VALUES (30, 1, 4, 'А-101')$sql$),
        (8, 'Неверный интервал времени', '23514', 'ck_booking_time',
            $sql$INSERT INTO booking VALUES (300, 1, 1, 10, 'создано', '2026-10-05 15:00', '2026-10-05 14:00')$sql$),
        (9, 'Недопустимый статус', '23514', 'ck_booking_status',
            $sql$UPDATE booking SET status = 'неизвестно' WHERE id_booking = 100$sql$)
    ) AS tests(test_no, action, expected_state, expected_constraint, statement)
    LOOP
        BEGIN
            EXECUTE t.statement;
            RAISE EXCEPTION 'Запрещённая операция неожиданно выполнена' USING ERRCODE = 'P0001';
        EXCEPTION WHEN OTHERS THEN
            GET STACKED DIAGNOSTICS actual_state = RETURNED_SQLSTATE,
                actual_constraint = CONSTRAINT_NAME, actual_message = MESSAGE_TEXT;
        END;
        INSERT INTO lw4_results VALUES
            (t.test_no, t.action, t.expected_state, actual_state,
             actual_constraint, actual_message,
             actual_state = t.expected_state
             AND (t.expected_constraint = '' OR actual_constraint = t.expected_constraint));
    END LOOP;
END $$;

SELECT * FROM lw4_results ORDER BY test_no;
SELECT bool_and(passed) AS all_tests_passed FROM lw4_results;
COMMIT;

-- Убедиться, что ошибочные операции не оставили изменений.
SELECT 'organization' AS table_name, count(*) FROM lab04_popov.organization
UNION ALL SELECT 'employee', count(*) FROM lab04_popov.employee
UNION ALL SELECT 'conversation_room', count(*) FROM lab04_popov.conversation_room
UNION ALL SELECT 'booking', count(*) FROM lab04_popov.booking;
SELECT * FROM lab04_popov.booking ORDER BY id_booking;
-- Таблица результатов сохраняется до завершения текущего сеанса.
SELECT * FROM pg_temp.lw4_results ORDER BY test_no;
