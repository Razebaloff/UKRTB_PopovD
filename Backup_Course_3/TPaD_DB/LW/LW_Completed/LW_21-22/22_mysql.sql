
-- MySQL 8.4. После 21_mysql_seed.sql и загрузки 21_data.sql. Выполнить один раз в одной сессии.
USE popov_mysql;
SELECT COUNT(*),COUNT(DISTINCT employee_id),MIN(starts_at),MAX(starts_at) FROM booking_perf;
SELECT status,COUNT(*) FROM booking_perf GROUP BY status ORDER BY status;
SELECT MIN(n),MAX(n) FROM (SELECT employee_id,COUNT(*) AS n FROM booking_perf GROUP BY employee_id) s;
ANALYZE TABLE booking_perf;
SHOW INDEX FROM booking_perf;

-- A1 — первый план для прогрева, затем пять измерений. Время последней строки корневого узла, мс.
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE employee_id=42;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE employee_id=42;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE employee_id=42;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE employee_id=42;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE employee_id=42;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE employee_id=42;
SELECT * FROM booking_perf WHERE employee_id=42;
CREATE INDEX ix_perf_employee ON booking_perf(employee_id);
ANALYZE TABLE booking_perf;
SHOW INDEX FROM booking_perf;

-- A2 — первый план для прогрева, затем пять измерений. Время последней строки корневого узла, мс.
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE employee_id=42;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE employee_id=42;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE employee_id=42;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE employee_id=42;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE employee_id=42;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE employee_id=42;
SELECT * FROM booking_perf WHERE employee_id=42;

-- B1 — первый план для прогрева, затем пять измерений. Время последней строки корневого узла, мс.
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE employee_id=42 AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE employee_id=42 AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE employee_id=42 AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE employee_id=42 AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE employee_id=42 AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE employee_id=42 AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
SELECT * FROM booking_perf WHERE employee_id=42 AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
DROP INDEX ix_perf_employee ON booking_perf;
CREATE INDEX ix_perf_employee_starts ON booking_perf(employee_id,starts_at);
ANALYZE TABLE booking_perf;
SHOW INDEX FROM booking_perf;

-- B2 — первый план для прогрева, затем пять измерений. Время последней строки корневого узла, мс.
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE employee_id=42 AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE employee_id=42 AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE employee_id=42 AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE employee_id=42 AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE employee_id=42 AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE employee_id=42 AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
SELECT * FROM booking_perf WHERE employee_id=42 AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;

-- C1 — первый план для прогрева, затем пять измерений. Время последней строки корневого узла, мс.
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE status='created' AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE status='created' AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE status='created' AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE status='created' AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE status='created' AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE status='created' AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
SELECT * FROM booking_perf WHERE status='created' AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
CREATE INDEX ix_perf_status_starts ON booking_perf(status,starts_at);
ANALYZE TABLE booking_perf;
SHOW INDEX FROM booking_perf;

-- C2 — первый план для прогрева, затем пять измерений. Время последней строки корневого узла, мс.
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE status='created' AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE status='created' AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE status='created' AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE status='created' AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE status='created' AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE status='created' AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
SELECT * FROM booking_perf WHERE status='created' AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;

-- C3 — первый план для прогрева, затем пять измерений. Время последней строки корневого узла, мс.
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE status='confirmed' AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE status='confirmed' AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE status='confirmed' AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE status='confirmed' AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE status='confirmed' AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
EXPLAIN ANALYZE SELECT * FROM booking_perf WHERE status='confirmed' AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
SELECT * FROM booking_perf WHERE status='confirmed' AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;

-- D. Две копии по 100000 строк. Один и тот же пакет, сдвинутый на год.
CREATE TABLE booking_perf_noidx (employee_id INT, starts_at DATETIME, status VARCHAR(20)) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
CREATE TABLE booking_perf_idx LIKE booking_perf_noidx;
INSERT INTO booking_perf_noidx SELECT * FROM booking_perf ORDER BY starts_at;
INSERT INTO booking_perf_idx SELECT * FROM booking_perf ORDER BY starts_at;
CREATE INDEX ix_test_employee_starts ON booking_perf_idx(employee_id,starts_at);
CREATE INDEX ix_test_status_starts ON booking_perf_idx(status,starts_at);
CREATE TEMPORARY TABLE booking_batch AS SELECT employee_id, DATE_ADD(starts_at, INTERVAL 1 YEAR) AS starts_at, status FROM booking_perf ORDER BY employee_id,starts_at,status LIMIT 1000;
SELECT COUNT(*) FROM booking_batch;

-- Прогрев
START TRANSACTION;
SET @t0=NOW(6);
INSERT INTO booking_perf_idx SELECT * FROM booking_batch;
SELECT TIMESTAMPDIFF(MICROSECOND,@t0,NOW(6))/1000 AS ms;
ROLLBACK;
START TRANSACTION;
SET @t0=NOW(6);
INSERT INTO booking_perf_noidx SELECT * FROM booking_batch;
SELECT TIMESTAMPDIFF(MICROSECOND,@t0,NOW(6))/1000 AS ms;
ROLLBACK;

-- Повтор 1
START TRANSACTION;
SET @t0=NOW(6);
INSERT INTO booking_perf_noidx SELECT * FROM booking_batch;
SELECT TIMESTAMPDIFF(MICROSECOND,@t0,NOW(6))/1000 AS ms;
ROLLBACK;
START TRANSACTION;
SET @t0=NOW(6);
INSERT INTO booking_perf_idx SELECT * FROM booking_batch;
SELECT TIMESTAMPDIFF(MICROSECOND,@t0,NOW(6))/1000 AS ms;
ROLLBACK;

-- Повтор 2
START TRANSACTION;
SET @t0=NOW(6);
INSERT INTO booking_perf_idx SELECT * FROM booking_batch;
SELECT TIMESTAMPDIFF(MICROSECOND,@t0,NOW(6))/1000 AS ms;
ROLLBACK;
START TRANSACTION;
SET @t0=NOW(6);
INSERT INTO booking_perf_noidx SELECT * FROM booking_batch;
SELECT TIMESTAMPDIFF(MICROSECOND,@t0,NOW(6))/1000 AS ms;
ROLLBACK;

-- Повтор 3
START TRANSACTION;
SET @t0=NOW(6);
INSERT INTO booking_perf_noidx SELECT * FROM booking_batch;
SELECT TIMESTAMPDIFF(MICROSECOND,@t0,NOW(6))/1000 AS ms;
ROLLBACK;
START TRANSACTION;
SET @t0=NOW(6);
INSERT INTO booking_perf_idx SELECT * FROM booking_batch;
SELECT TIMESTAMPDIFF(MICROSECOND,@t0,NOW(6))/1000 AS ms;
ROLLBACK;

-- Повтор 4
START TRANSACTION;
SET @t0=NOW(6);
INSERT INTO booking_perf_idx SELECT * FROM booking_batch;
SELECT TIMESTAMPDIFF(MICROSECOND,@t0,NOW(6))/1000 AS ms;
ROLLBACK;
START TRANSACTION;
SET @t0=NOW(6);
INSERT INTO booking_perf_noidx SELECT * FROM booking_batch;
SELECT TIMESTAMPDIFF(MICROSECOND,@t0,NOW(6))/1000 AS ms;
ROLLBACK;

-- Повтор 5
START TRANSACTION;
SET @t0=NOW(6);
INSERT INTO booking_perf_noidx SELECT * FROM booking_batch;
SELECT TIMESTAMPDIFF(MICROSECOND,@t0,NOW(6))/1000 AS ms;
ROLLBACK;
START TRANSACTION;
SET @t0=NOW(6);
INSERT INTO booking_perf_idx SELECT * FROM booking_batch;
SELECT TIMESTAMPDIFF(MICROSECOND,@t0,NOW(6))/1000 AS ms;
ROLLBACK;
SELECT COUNT(*) FROM booking_perf_noidx;
SELECT COUNT(*) FROM booking_perf_idx;
ANALYZE TABLE booking_perf_noidx,booking_perf_idx;
SELECT TABLE_NAME,DATA_LENGTH,INDEX_LENGTH FROM information_schema.TABLES WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME IN ('booking_perf_noidx','booking_perf_idx') ORDER BY TABLE_NAME;
