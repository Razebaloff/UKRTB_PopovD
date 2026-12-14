-- Однократная миграция заполненной копии ЛР 4. В новой базе сначала 00_start.sql.
-- При ошибке выполните ROLLBACK. Исходные таблицы и ключи не пересоздаются.
BEGIN;
SET LOCAL search_path TO lab04_popov, pg_catalog;
-- M1. Снимок для проверки сохранности всех четырёх исходных отношений.
CREATE TEMP TABLE old_org ON COMMIT DROP AS SELECT * FROM organization;
CREATE TEMP TABLE old_emp ON COMMIT DROP AS SELECT * FROM employee;
CREATE TEMP TABLE old_room ON COMMIT DROP AS SELECT * FROM conversation_room;
CREATE TEMP TABLE old_booking ON COMMIT DROP AS SELECT * FROM booking;
SELECT count(*) AS bookings_before FROM booking;
SELECT id_booking,id_conversation_room FROM booking WHERE id_booking=101;

-- M2. Номер офиса служит его кодом. Существующие комнаты получают офис 1.
CREATE TABLE office (office_id integer CONSTRAINT pk_office PRIMARY KEY);
INSERT INTO office VALUES (1);
ALTER TABLE conversation_room ADD COLUMN office_id integer;
UPDATE conversation_room SET office_id=1 WHERE office_id IS NULL;
SELECT count(*) AS missing_offices FROM conversation_room WHERE office_id IS NULL;
SELECT count(*) AS invalid_offices FROM conversation_room r
WHERE NOT EXISTS (SELECT 1 FROM office o WHERE o.office_id=r.office_id);

-- M3. После заполнения ужесточаем ссылку. Неверные значения остановят транзакцию.
ALTER TABLE conversation_room ADD CONSTRAINT fk_room_office
 FOREIGN KEY (office_id) REFERENCES office(office_id) ON DELETE RESTRICT;
ALTER TABLE conversation_room ALTER COLUMN office_id SET NOT NULL;
ALTER TABLE conversation_room ADD CONSTRAINT uq_office_room_code UNIQUE (office_id,room_code);

-- M4. В каталоге ищем именно прежний одноатрибутный UNIQUE кода, не его индекс или PK.
SELECT conname, pg_get_constraintdef(oid) AS definition FROM pg_constraint
WHERE conrelid='lab04_popov.conversation_room'::regclass
  AND contype='u' AND pg_get_constraintdef(oid)='UNIQUE (room_code)';
-- В DDL ЛР 4 и в результате запроса это uq_room_code.
ALTER TABLE conversation_room DROP CONSTRAINT uq_room_code;
ALTER TABLE conversation_room ADD COLUMN is_active boolean NOT NULL DEFAULT true;

-- M5. Организатор остаётся в booking. Он также может быть приглашён.
CREATE TABLE invitation (
 id_booking integer NOT NULL,
 id_employee integer NOT NULL,
 response text NOT NULL DEFAULT 'ожидается',
 CONSTRAINT pk_invitation PRIMARY KEY (id_booking,id_employee),
 CONSTRAINT fk_invitation_booking FOREIGN KEY (id_booking) REFERENCES booking(id_booking) ON DELETE RESTRICT,
 CONSTRAINT fk_invitation_employee FOREIGN KEY (id_employee) REFERENCES employee(id_employee) ON DELETE RESTRICT,
 CONSTRAINT ck_invitation_response CHECK (response IN ('ожидается','принято','отклонено'))
);
-- is_active фиксирует состояние. Новую бронь для неактивной комнаты должна исключать операция создания.
-- M6. Симметрическая разность по всем исходным полям. Для каждой таблицы ожидается 0.
-- Контроль исходных полей
SELECT 'organization' AS relation, count(*) AS differences FROM (
 (SELECT * FROM old_org EXCEPT SELECT * FROM organization)
 UNION ALL
 (SELECT * FROM organization EXCEPT SELECT * FROM old_org)
) AS diff
UNION ALL
SELECT 'employee' AS relation, count(*) AS differences FROM (
 (SELECT * FROM old_emp EXCEPT SELECT * FROM employee)
 UNION ALL
 (SELECT * FROM employee EXCEPT SELECT * FROM old_emp)
) AS diff
UNION ALL
SELECT 'conversation_room' AS relation, count(*) AS differences FROM (
 (SELECT * FROM old_room EXCEPT SELECT id_conversation_room,id_organization,capacity,room_code FROM conversation_room)
 UNION ALL
 (SELECT id_conversation_room,id_organization,capacity,room_code FROM conversation_room EXCEPT SELECT * FROM old_room)
) AS diff
UNION ALL
SELECT 'booking' AS relation, count(*) AS differences FROM (
 (SELECT * FROM old_booking EXCEPT SELECT * FROM booking)
 UNION ALL
 (SELECT * FROM booking EXCEPT SELECT * FROM old_booking)
) AS diff;
SELECT id_booking,id_conversation_room FROM booking WHERE id_booking=101;
SELECT count(*) AS bookings_after FROM booking;
SELECT id_conversation_room,room_code,office_id,is_active FROM conversation_room ORDER BY id_conversation_room;
COMMIT;
