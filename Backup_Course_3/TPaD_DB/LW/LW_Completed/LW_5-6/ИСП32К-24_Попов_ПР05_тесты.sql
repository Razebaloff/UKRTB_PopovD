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

-- 05.3 | Прогноз: RESTRICT: удаление родителя 1 отклонится. SQLSTATE 23503.
BEGIN;
CREATE TEMP TABLE parent_demo (
    id integer PRIMARY KEY
);
CREATE TEMP TABLE child_demo (
    id integer PRIMARY KEY,
    parent_id integer NOT NULL,
    CONSTRAINT fk_demo_restrict
        FOREIGN KEY (parent_id) REFERENCES parent_demo(id)
        ON DELETE RESTRICT
);
INSERT INTO parent_demo VALUES (1);
INSERT INTO child_demo VALUES (10, 1);
SELECT * FROM parent_demo;
SELECT * FROM child_demo;
-- Выполнить отдельно: ожидаемый отказ.
DELETE FROM parent_demo WHERE id = 1;
-- Откат выполнить отдельной командой.
ROLLBACK;

-- 05.4 | Прогноз: CASCADE: останется (20,2); удаление ребёнка 20 оставит родителя 2.
BEGIN;
CREATE TEMP TABLE parent_demo (
    id integer PRIMARY KEY
);
CREATE TEMP TABLE child_demo (
    id integer PRIMARY KEY,
    parent_id integer NOT NULL,
    CONSTRAINT fk_demo_cascade
        FOREIGN KEY (parent_id) REFERENCES parent_demo(id)
        ON DELETE CASCADE
);
INSERT INTO parent_demo VALUES (1), (2);
INSERT INTO child_demo VALUES (10, 1), (11, 1), (20, 2);
SELECT * FROM child_demo ORDER BY id;
DELETE FROM parent_demo WHERE id = 1;
SELECT * FROM parent_demo ORDER BY id;
SELECT * FROM child_demo ORDER BY id;
DELETE FROM child_demo WHERE id = 20;
SELECT * FROM parent_demo ORDER BY id;
SELECT COUNT(*) AS children_left FROM child_demo;
-- Откат выполнить отдельной командой.
ROLLBACK;

-- 05.5 | Прогноз: SET NULL: все три потомка сохранятся, у двух ссылка станет NULL.
BEGIN;
CREATE TEMP TABLE parent_demo (
    id integer PRIMARY KEY
);
CREATE TEMP TABLE child_demo (
    id integer PRIMARY KEY,
    parent_id integer,
    CONSTRAINT fk_demo_set_null
        FOREIGN KEY (parent_id) REFERENCES parent_demo(id)
        ON DELETE SET NULL
);
INSERT INTO parent_demo VALUES (1), (2);
INSERT INTO child_demo VALUES (10, 1), (11, 1), (20, 2);
DELETE FROM parent_demo WHERE id = 1;
SELECT * FROM parent_demo ORDER BY id;
SELECT * FROM child_demo ORDER BY id;
SELECT COUNT(*) AS empty_references
FROM child_demo WHERE parent_id IS NULL;
-- Откат выполнить отдельной командой.
ROLLBACK;

-- 05.6 | Прогноз: SET NULL + NOT NULL: при DELETE возникнет ошибка обязательности. SQLSTATE 23502.
BEGIN;
CREATE TEMP TABLE parent_demo (
    id integer PRIMARY KEY
);
CREATE TEMP TABLE child_demo (
    id integer PRIMARY KEY,
    parent_id integer NOT NULL,
    CONSTRAINT fk_demo_set_null_required
        FOREIGN KEY (parent_id) REFERENCES parent_demo(id)
        ON DELETE SET NULL
);
INSERT INTO parent_demo VALUES (1);
INSERT INTO child_demo VALUES (10, 1);
-- Выполнить отдельно: ожидаемый отказ.
DELETE FROM parent_demo WHERE id = 1;
-- Откат выполнить отдельной командой.
ROLLBACK;

-- 05.7 | Прогноз: Составной FK: две реальные пары пройдут, (1,202) будет отвергнута. SQLSTATE 23503.
BEGIN;
CREATE TEMP TABLE room_pair_demo (
    building_id integer NOT NULL,
    room_no integer NOT NULL,
    CONSTRAINT pk_room_pair_demo PRIMARY KEY (building_id, room_no)
);
CREATE TEMP TABLE booking_pair_demo (
    booking_id integer PRIMARY KEY,
    building_id integer NOT NULL,
    room_no integer NOT NULL,
    CONSTRAINT fk_booking_room_pair
        FOREIGN KEY (building_id, room_no)
        REFERENCES room_pair_demo(building_id, room_no)
        ON DELETE RESTRICT
);
INSERT INTO room_pair_demo VALUES (1, 101), (2, 202);
INSERT INTO booking_pair_demo VALUES (1001, 1, 101), (1002, 2, 202);
SELECT * FROM booking_pair_demo ORDER BY booking_id;
-- Выполнить отдельно: ожидаемый отказ.
INSERT INTO booking_pair_demo VALUES (1003, 1, 202);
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
