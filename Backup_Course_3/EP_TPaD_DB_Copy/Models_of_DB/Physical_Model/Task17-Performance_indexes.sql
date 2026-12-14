-- Task17: оптимизация существующих путей выборки. PostgreSQL 18.
-- Выполнять владельцем БД в период без активных записей.
BEGIN;
CREATE INDEX IF NOT EXISTS hockey_booking_owner_date_slot_idx
 ON public.hockey_booking(id_account,booking_date,slot);
CREATE INDEX IF NOT EXISTS hockey_booking_date_slot_idx
 ON public.hockey_booking(booking_date,slot);
CREATE INDEX IF NOT EXISTS rent_session_service_start_end_idx
 ON public.rent_session(id_service,start_time,end_time);
CREATE INDEX IF NOT EXISTS order_on_rent_session_idx
 ON public.order_on_rent(id_rent_session);
-- Поддержка связей исходной модели, используемых при поиске пересечений и удалении.
ANALYZE public.hockey_booking;
ANALYZE public.hockey_booking_zone;
ANALYZE public.rent_session;
ANALYZE public.order_on_rent;
COMMIT;
-- Фактический выбор плана зависит от статистики и количества строк.
-- Никаких изменений существующих данных, прав, ограничений или настроек сервера.
