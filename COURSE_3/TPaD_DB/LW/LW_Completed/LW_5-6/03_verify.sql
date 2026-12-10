-- Выполнить до опытов, после откатов и в новой БД после 01_DDL.sql и 02_seed.sql.
SELECT current_database() AS database_name, current_user AS user_name, version() AS server_version;
SELECT 'organization' AS relation, count(*) AS rows FROM lab04_popov.organization
UNION ALL
SELECT 'employee' AS relation, count(*) AS rows FROM lab04_popov.employee
UNION ALL
SELECT 'conversation_room' AS relation, count(*) AS rows FROM lab04_popov.conversation_room
UNION ALL
SELECT 'booking' AS relation, count(*) AS rows FROM lab04_popov.booking
ORDER BY relation;
SELECT status,count(*) FROM lab04_popov.booking GROUP BY status ORDER BY status;
SELECT count(*) AS missing_patronymics FROM lab04_popov.employee WHERE patronymic IS NULL;
SELECT (SELECT count(*) FROM lab04_popov.booking WHERE id_booking BETWEEN 9001 AND 9009) AS test_bookings,
       (SELECT count(*) FROM lab04_popov.conversation_room WHERE id_conversation_room BETWEEN 9001 AND 9009) AS test_rooms,
       (SELECT count(*) FROM lab04_popov.employee WHERE id_employee=999) AS employee_999;
SELECT e.id_employee, count(b.id_booking) AS bookings FROM lab04_popov.employee e
LEFT JOIN lab04_popov.booking b USING (id_employee) GROUP BY e.id_employee ORDER BY e.id_employee;
SELECT r.id_conversation_room, count(b.id_booking) AS bookings FROM lab04_popov.conversation_room r
LEFT JOIN lab04_popov.booking b USING (id_conversation_room) GROUP BY r.id_conversation_room ORDER BY r.id_conversation_room;
SELECT conrelid::regclass AS relation,conname,pg_get_constraintdef(oid) AS definition
FROM pg_constraint WHERE connamespace='lab04_popov'::regnamespace ORDER BY conrelid::regclass::text,conname;
SELECT table_name,column_name,is_nullable,column_default FROM information_schema.columns
WHERE table_schema='lab04_popov' ORDER BY table_name,ordinal_position;
SELECT * FROM lab04_popov.organization ORDER BY id_organization;
SELECT * FROM lab04_popov.employee ORDER BY id_employee;
SELECT * FROM lab04_popov.conversation_room ORDER BY id_conversation_room;
SELECT * FROM lab04_popov.booking ORDER BY id_booking;
