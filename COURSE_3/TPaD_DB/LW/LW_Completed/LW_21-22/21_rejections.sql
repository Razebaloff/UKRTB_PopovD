-- В MySQL Workbench после 21_mysql_seed.sql выбрать popov_mysql.
-- Выделять каждую вставку отдельно. Обе ошибки ожидаемы.
USE popov_mysql;
-- 1452: время верное, но сотрудника 999 нет.
INSERT INTO booking VALUES (1001,999,'2026-12-10 09:00','2026-12-10 10:00','created');
-- 3819: сотрудник 1 существует, но конец раньше начала.
INSERT INTO booking VALUES (1002,1,'2026-12-10 10:00','2026-12-10 09:00','created');
SELECT COUNT(*) AS total FROM booking;
SELECT COUNT(*) AS invalid_rows FROM booking WHERE booking_id IN (1001,1002,1003);
