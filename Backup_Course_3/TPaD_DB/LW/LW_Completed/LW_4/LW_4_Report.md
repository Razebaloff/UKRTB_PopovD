# Лабораторная работа № 4
## Создание схемы базы данных средствами SQL DDL

**Цель:** реализовать логическую модель в PostgreSQL командами DDL и проверить целостность данных.

**Предметная область:** бронирование переговорных. СУБД по заданию — PostgreSQL 15 или новее; клиент для демонстрации — pgAdmin 4. Фактическая версия выводится командой SELECT version(). Запуск на сервере и скриншоты ещё не получены.

## Задание 1. Спецификация физической схемы

Соответствие: Organization → organization; Employee → employee; Conversation room → conversation_room; Booking → booking. Сохранены четыре сущности и их первичные ключи. Для реализации концептуальных связей 1:N внешние ключи перенесены в дочерние таблицы. Ссылка Booking.ID_Condition исключена: в концептуальной модели нет сущности Condition, состояние задаёт атрибут status. Опечатки legal_adress и partonymic исправлены. Исходная диаграмма сохранена без изменений.

| Таблица | Столбец | Смысл | Тип PostgreSQL | NULL? | Ограничение / DEFAULT |
|---|---|---|---|---|---|
| organization | id_organization | Идентификатор | integer | Нет | PK |
| organization | first_name | Название | text | Нет | NOT NULL |
| organization | legal_address | Юридический адрес | text | Нет | NOT NULL |
| employee | id_employee | Идентификатор | integer | Нет | PK |
| employee | id_organization | Организация | integer | Нет | FK |
| employee | post | Должность | text | Нет | NOT NULL |
| employee | surname | Фамилия | text | Нет | NOT NULL |
| employee | first_name | Имя | text | Нет | NOT NULL |
| employee | patronymic | Отчество | text | Да | Без DEFAULT |
| conversation_room | id_conversation_room | Идентификатор | integer | Нет | PK |
| conversation_room | id_organization | Организация | integer | Нет | FK |
| conversation_room | capacity | Вместимость | integer | Нет | CHECK > 0 |
| conversation_room | room_code | Код комнаты | text | Нет | UNIQUE (AK) |
| booking | id_booking | Идентификатор | integer | Нет | PK |
| booking | id_organization | Организация | integer | Нет | FK |
| booking | id_employee | Сотрудник | integer | Нет | FK |
| booking | id_conversation_room | Комната | integer | Нет | FK |
| booking | status | Состояние | text | Нет | CHECK; DEFAULT 'создано' |
| booking | time_of_start | Начало | timestamp | Нет | CHECK интервала |
| booking | time_of_end | Окончание | timestamp | Нет | CHECK интервала |

**Каталог ограничений**

| Ограничение | Таблица и столбцы | Правило | Проверочный пример |
|---|---|---|---|
| pk_organization | organization.id_organization | Уникальный идентификатор | Повтор ID 1 |
| pk_employee | employee.id_employee | Уникальный идентификатор | Повтор ID 1 |
| pk_conversation_room | conversation_room.id_conversation_room | Уникальный идентификатор | Повтор ID 10 |
| pk_booking | booking.id_booking | Уникальный идентификатор | Повтор ID 100 |
| fk_employee_organization | employee.id_organization | Организация существует | ID 999 |
| fk_room_organization | conversation_room.id_organization | Организация существует | ID 999 |
| fk_booking_organization | booking.id_organization | Организация существует | ID 999 |
| fk_booking_employee | booking.id_employee | Сотрудник существует | ID 999 |
| fk_booking_room | booking.id_conversation_room | Комната существует | ID 999 |
| uq_room_code | conversation_room.room_code | Код уникален | Повтор А-101 |
| ck_room_capacity | conversation_room.capacity | Вместимость > 0 | -1 |
| ck_booking_status | booking.status | Допустимы три состояния | 'неизвестно' |
| ck_booking_time | booking.time_of_start, time_of_end | Окончание позже начала | 15:00–14:00 |
| NOT NULL | Все столбцы, кроме patronymic | Обязательное значение | Пропуск first_name |
| DEFAULT | booking.status | Начальное состояние | Пропуск status |
| ON DELETE RESTRICT | Все пять FK | Сохранение связанных записей | Удаление организации 1 |

**Обоснование:** integer подходит для идентификаторов и целой вместимости; text — для строк без обоснованного ограничения длины и буквенно-цифрового кода комнаты; timestamp — для локального времени начала и окончания. Отчество необязательно. DEFAULT 'создано' отражает начальное состояние бронирования. ON DELETE RESTRICT запрещает удаление используемых родителей и защищает историю.

## Задание 2. Реализация DDL

Скрипт LW_4.sql создаёт схему lab04_popov и таблицы в порядке organization → employee → conversation_room → booking. При повторном запуске удаляются только эти четыре учебные таблицы в обратном порядке, затем создаются заново. Скрипт содержит именованные PK, FK, UNIQUE, CHECK, NOT NULL и DEFAULT. Запускать только в собственной учебной базе: повторный запуск заменяет тестовые данные.

Бизнес-правила, требующие отдельного механизма: отсутствие пересечения подтверждённых бронирований одной комнаты; принадлежность сотрудника и комнаты организации бронирования; сохранение отменённых бронирований (смена статуса вместо удаления). Простое CHECK одной строки не контролирует данные других строк и таблиц.

## Задание 3. Проверка целостности

В скрипте предусмотрены две согласованные строки на таблицу (8 всего). Результаты всех проверок, SQLSTATE и фактические сообщения PostgreSQL выводятся таблицей lw4_results. Ошибочные команды изолированы во вложенных блоках EXCEPTION и откатываются.

| № | Действие / SQL (полный код в LW_4.sql) | Ожидается | Фактический результат | Ограничение |
|---|---|---|---|---|
| 1 | INSERT в четыре таблицы | 2 строки на таблицу; статус 'создано' | После запуска | PK/FK/DEFAULT |
| 2 | INSERT organization с ID 1 | 23505 | После запуска | pk_organization |
| 3 | INSERT organization без first_name | 23502 | После запуска | NOT NULL |
| 4 | INSERT комнаты с capacity=-1 | 23514 | После запуска | ck_room_capacity |
| 5 | INSERT employee с id_organization=999 | 23503 | После запуска | fk_employee_organization |
| 6 | DELETE organization с ID 1 | 23503 | После запуска | ON DELETE RESTRICT |
| 7 | INSERT комнаты с кодом А-101 | 23505 | После запуска | uq_room_code |
| 8 | INSERT booking с окончанием до начала | 23514 | После запуска | ck_booking_time |
| 9 | UPDATE booking: status='неизвестно' | 23514 | После запуска | ck_booking_status |

**Фиксация результатов:** выполнить LW_4.sql в Query Tool учебной БД. Сохранить результат SELECT version(), вывод структуры столбцов и ограничений, таблицу lw4_results и итог all_tests_passed. Если клиент показывает только последний результат, выделять и выполнять отдельные диагностические SELECT; блок тестов от BEGIN до COMMIT запускать целиком. Внести фактические результаты в таблицу отчёта. Серверный запуск не подтверждён.

## Контрольные вопросы

1. DDL определяет структуру (CREATE TABLE); DML изменяет данные (INSERT).
2. Телефон, ISBN и артикул — идентификаторы; text сохраняет ведущие нули и символы.
3. PRIMARY KEY идентифицирует строку; UNIQUE запрещает дубликаты; FOREIGN KEY обеспечивает ссылочную целостность.
4. CHECK допускает UNKNOWN при NULL, поэтому обязательность требует NOT NULL.
5. Ссылка на несуществующего родителя вызывает нарушение FK; строка не вставляется.
6. CASCADE удаляет зависимые записи и может уничтожить историю.
7. Пересечение интервалов требует сравнения разных строк, а обычный CHECK проверяет текущую строку.
8. Проверить создание с нуля, все ключи, ограничения, корректные и ошибочные данные, повторный запуск.

## Вывод

Разработана физическая схема с четырьмя таблицами, пятью внешними ключами и ограничениями целостности; подготовлены положительные и отрицательные тесты. Правила межстрочного и межтабличного контроля выделены отдельно. Окончательный вывод о срабатывании ограничений делается после фактического запуска в PostgreSQL.

Источник: LW_4_Create_scheme_SQL.docx (методичка), Conceptual_and_logical_models.drawio (исходная модель).
