-- Task18: диагностика производительности, PostgreSQL 18.
-- Выполнять на тестовой копии после Task17. Без изменения данных.
BEGIN READ ONLY;
SET LOCAL statement_timeout = '30s';
-- Выборка расписания на текущую неделю. Для сопоставления до/после используйте одинаковую дату.
EXPLAIN (ANALYZE, BUFFERS)
SELECT b.id_booking,b.booking_date,b.slot,sum(z.zone)::int
FROM public.hockey_booking b JOIN public.hockey_booking_zone z USING(id_booking)
WHERE z.active AND b.booking_date>=current_date AND b.booking_date<current_date+7
  AND z.booking_date>=current_date AND z.booking_date<current_date+7
GROUP BY b.id_booking;

-- Поиск старых заказов с пересечением интервала, включая исключение новых броней.
EXPLAIN (ANALYZE, BUFFERS)
SELECT 1 FROM public.order_on_rent o
JOIN public.rent_session s USING(id_rent_session)
JOIN public.accept ac USING(id_accept)
WHERE s.id_service=(SELECT id_service FROM public.hockey_zone_tariff WHERE zone=1)
AND ac.condition<>'Отменён'
AND s.start_time<current_date+time '09:00'
AND s.end_time>current_date+time '08:00'
AND NOT EXISTS(SELECT 1 FROM public.hockey_booking_zone z WHERE z.id_order_on_rent=o.id_order_on_rent);

-- Выборка заказов одного владельца; подставляется реальный существующий ID.
EXPLAIN (ANALYZE, BUFFERS)
SELECT id_booking,booking_date,slot,zones,tenant,status,price,login,id_account
FROM public.hockey_order_report
WHERE id_account=(SELECT min(id_account) FROM public.hockey_account)
ORDER BY booking_date,slot,id_booking;

SELECT relname,n_live_tup,n_dead_tup,last_analyze,last_autoanalyze
FROM pg_stat_user_tables WHERE schemaname='public' ORDER BY relname;
SELECT relname,indexrelname,idx_scan,pg_size_pretty(pg_relation_size(indexrelid)) AS size
FROM pg_stat_user_indexes WHERE schemaname='public' ORDER BY relname,indexrelname;
ROLLBACK;
-- Нулевой idx_scan сам по себе не доказывает ненужность индекса.
