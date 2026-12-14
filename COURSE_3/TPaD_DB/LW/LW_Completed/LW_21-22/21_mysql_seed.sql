-- MySQL 8.4. Выполнить один раз на отдельном учебном сервере без popov_mysql.
CREATE DATABASE popov_mysql CHARACTER SET utf8mb4;
USE popov_mysql;
SELECT VERSION(), DATABASE(), @@sql_mode;
CREATE TABLE employee (
    employee_id INT PRIMARY KEY,
    full_name VARCHAR(100) NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
CREATE TABLE booking (
    booking_id INT PRIMARY KEY,
    employee_id INT NOT NULL,
    starts_at DATETIME NOT NULL,
    ends_at DATETIME NOT NULL,
    status VARCHAR(20) NOT NULL,
    CONSTRAINT fk_booking_employee FOREIGN KEY (employee_id)
        REFERENCES employee(employee_id),
    CONSTRAINT ck_booking_time CHECK (ends_at > starts_at)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
INSERT INTO employee VALUES (1,'Анна'),(2,'Борис');
INSERT INTO booking VALUES
 (101,1,'2026-10-12 09:00','2026-10-12 10:00','confirmed'),
 (102,2,'2026-10-12 10:00','2026-10-12 11:00','created'),
 (103,1,'2026-10-13 09:00','2026-10-13 10:00','cancelled');
SELECT b.booking_id,e.full_name,b.starts_at,b.ends_at,b.status
FROM booking b INNER JOIN employee e ON b.employee_id=e.employee_id
ORDER BY b.booking_id;
SELECT employee_id, COUNT(*) AS booking_count FROM booking
GROUP BY employee_id ORDER BY employee_id;
START TRANSACTION;
INSERT INTO booking VALUES (1003,1,'2026-12-10 12:00','2026-12-10 13:00','created');
SELECT * FROM booking WHERE booking_id=1003;
ROLLBACK;
SELECT COUNT(*) AS remaining FROM booking WHERE booking_id=1003;
CREATE TABLE booking_perf (
    employee_id INT, starts_at DATETIME, status VARCHAR(20)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
-- Выполнить отдельно две команды из 21_rejections.sql.
-- Затем загрузить общий файл 21_data.sql, созданный генератором.
