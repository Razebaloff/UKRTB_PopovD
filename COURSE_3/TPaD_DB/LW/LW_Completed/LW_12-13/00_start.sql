-- Исходная копия для миграции: структура ЛР 4, записи ЛР 5–6. Выполнить один раз.
-- Только в пустой учебной БД. Таблицы и ограничения из ЛР 4; без DROP.
BEGIN;
CREATE SCHEMA lab04_popov;
SET LOCAL search_path TO lab04_popov, pg_catalog;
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
COMMIT;

-- Фиксированные данные ЛР 4 дополнены до требований ПР06. Запустить один раз после DDL.
BEGIN;
SET LOCAL search_path TO lab04_popov, pg_catalog;
INSERT INTO organization VALUES
    (1, 'Альфа', 'Уфа, Учебная улица, 1'),
    (2, 'Бета', 'Уфа, Учебная улица, 2');
INSERT INTO employee VALUES
    (1, 1, 'Менеджер', 'Иванов', 'Иван', 'Иванович'),
    (2, 2, 'Специалист', 'Петрова', 'Анна', NULL);
INSERT INTO conversation_room VALUES
    (10, 1, 8, 'А-101'),
    (20, 2, 12, 'Б-201');
INSERT INTO organization VALUES (3,'Гамма','Уфа, Учебная улица, 3');
INSERT INTO employee VALUES
 (3,1,'Аналитик','Зимина','Вера',NULL),
 (4,1,'Инженер','Иванов','Иван','Иванович');
INSERT INTO conversation_room VALUES (30,1,6,'А-301'),(40,1,1,'А-401');
INSERT INTO booking
    (id_booking, id_organization, id_employee, id_conversation_room,
     time_of_start, time_of_end)
VALUES (100, 1, 1, 10, '2026-10-05 10:00', '2026-10-05 11:00');
INSERT INTO booking VALUES
    (200, 2, 2, 20, 'отменено', '2026-10-05 12:00', '2026-10-05 13:00');

INSERT INTO booking (id_booking,id_organization,id_employee,id_conversation_room,status,time_of_start,time_of_end) VALUES
 (101,1,1,10,'подтверждено','2026-10-12 09:00','2026-10-12 10:00'),
 (102,1,1,10,'подтверждено','2026-10-12 10:00','2026-10-12 11:00'),
 (103,2,2,20,'подтверждено','2026-10-12 11:00','2026-10-12 12:00'),
 (104,1,3,30,'подтверждено','2026-10-12 09:00','2026-10-12 10:00'),
 (105,2,2,20,'создано','2026-10-13 12:00','2026-10-13 13:00'),
 (106,1,1,10,'отменено','2026-10-13 13:00','2026-10-13 14:00');
COMMIT;
