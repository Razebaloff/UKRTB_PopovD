-- PostgreSQL. Отдельная пустая база popov_pg. Выполнять по этапам.
-- Этап 1
SELECT version(),current_database();
CREATE TABLE booking_perf(employee_id integer, starts_at timestamp, status varchar(20));
-- Здесь выполнить общий 21_data.sql из генератора в той же БД.
-- Этап 2
SELECT COUNT(*),COUNT(DISTINCT employee_id),MIN(starts_at),MAX(starts_at) FROM booking_perf;
SELECT status,COUNT(*) FROM booking_perf GROUP BY status ORDER BY status;
SELECT MIN(n),MAX(n) FROM (SELECT employee_id,COUNT(*) AS n FROM booking_perf GROUP BY employee_id) s;
CREATE INDEX ix_perf_created ON booking_perf(starts_at) WHERE status='created';
ANALYZE booking_perf;
EXPLAIN ANALYZE SELECT * FROM booking_perf
WHERE status='created' AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
EXPLAIN ANALYZE SELECT * FROM booking_perf
WHERE status='confirmed' AND starts_at >= '2026-02-01' ORDER BY starts_at LIMIT 10;
SELECT pg_relation_size('ix_perf_created') AS index_bytes;
