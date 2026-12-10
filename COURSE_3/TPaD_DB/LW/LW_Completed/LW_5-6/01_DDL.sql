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
