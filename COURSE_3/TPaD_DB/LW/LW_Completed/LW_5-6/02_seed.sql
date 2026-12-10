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
