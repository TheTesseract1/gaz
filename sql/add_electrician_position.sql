-- =====================================================================
--  Газпромнефть ИТО — учёт оборудования
--  Вспомогательный скрипт: должность «Техник-электрик»
--
--  В исходном дампе таблица Positions НЕ содержит должности
--  «Техник-электрик»: это слово хранится только в Departments (id_dept = 4).
--  Чтобы начальник отдела мог выдать сотруднику корректную должность,
--  выполните этот скрипт один раз в MySQL Workbench.
--
--  Приложение определяет техника-электрика и по должности, и по отделу,
--  поэтому демонстрационный осмотр ремонтов работает в обоих случаях.
-- =====================================================================

USE `isp-41_kaydash_av_DATA_BASE`;

-- 1. Должность «Техник-электрик» (добавляется только если её ещё нет).
SET @electrician_position := (
    SELECT `id_pos` FROM `Positions` WHERE `pos_name` = 'Техник-электрик' LIMIT 1
);

INSERT INTO `Positions` (`pos_name`)
SELECT 'Техник-электрик' FROM DUAL
WHERE @electrician_position IS NULL;

-- 2. Демонстрационная учётная запись техника-электрика.
--    Логин и пароль совпадают со стилем остальных демо-аккаунтов.
SET @electrician_position := (
    SELECT `id_pos` FROM `Positions` WHERE `pos_name` = 'Техник-электрик' LIMIT 1
);

INSERT INTO `Employees`
    (`first_name`, `last_name`, `patronymic`, `id_dept`, `id_pos`, `phone`, `email`, `password`)
SELECT
    'Сергей', 'Кузнецов', 'Петрович', 1, @electrician_position,
    '+7 (927) 100-01-05', 's.kuznetsov@gpn-ito.local', 'root123'
FROM DUAL
WHERE @electrician_position IS NOT NULL
  AND NOT EXISTS (
      SELECT 1 FROM `Employees` WHERE `email` = 's.kuznetsov@gpn-ito.local'
  );

-- Проверка результата.
SELECT e.`email`, p.`pos_name`, d.`dept_name`
FROM `Employees` e
JOIN `Positions` p ON p.`id_pos` = e.`id_pos`
JOIN `Departments` d ON d.`id_dept` = e.`id_dept`
ORDER BY e.`id_emp`;
