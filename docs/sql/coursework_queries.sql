-- ==========================================
-- 1. ПРОСТОЙ SELECT
-- Получение списка активных сотрудников
-- ==========================================

SELECT
    id,
    first_name,
    last_name,
    email,
    is_active
FROM app_user
WHERE is_active = TRUE;


-- ==========================================
-- 2. ПРОСТОЙ SELECT
-- Получение активных точек доступа
-- ==========================================

SELECT
    id,
    name,
    location
FROM access_point
WHERE is_active = TRUE;


-- ==========================================
-- 3. СЛОЖНЫЙ SELECT
-- Информация о сотрудниках и их учётных записях
-- ==========================================

SELECT
    u.id,
    u.first_name,
    u.last_name,
    u.email,
    d.name AS department,
    p.name AS position,
    a.username,
    r.name AS role
FROM app_user u
LEFT JOIN department d ON u.department_id = d.id
LEFT JOIN position p ON u.position_id = p.id
LEFT JOIN account a ON u.id = a.user_id
LEFT JOIN role r ON a.role_id = r.id
ORDER BY u.last_name;


-- ==========================================
-- 4. СЛОЖНЫЙ SELECT
-- Статистика операций по точкам доступа
-- ==========================================

SELECT
    ap.name AS access_point,
    COUNT(al.id) AS total_attempts,
    COUNT(*) FILTER (WHERE als.name = 'Confirmed') AS successful,
    COUNT(*) FILTER (WHERE als.name <> 'Confirmed') AS unsuccessful
FROM access_point ap
LEFT JOIN access_log al ON ap.id = al.access_point_id
LEFT JOIN access_log_status als ON al.status_id = als.id
GROUP BY ap.id, ap.name
ORDER BY total_attempts DESC;


-- ==========================================
-- 5. СЛОЖНЫЙ SELECT
-- История проверок с информацией о сотрудниках
-- ==========================================

SELECT
    al.id,
    al.timestamp,
    ap.name AS access_point,
    als.name AS status,
    u.first_name,
    u.last_name,
    al.similarity_score
FROM access_log al
JOIN access_point ap ON al.access_point_id = ap.id
JOIN access_log_status als ON al.status_id = als.id
LEFT JOIN app_user u ON al.user_id = u.id
ORDER BY al.timestamp DESC;


-- ==========================================
-- 6. ВЛОЖЕННЫЙ SELECT
-- Сотрудники, имеющие биометрические данные
-- ==========================================

SELECT
    id,
    first_name,
    last_name,
    email
FROM app_user
WHERE id IN (
    SELECT f.user_id
    FROM face f
    WHERE EXISTS (
        SELECT 1
        FROM face_embedding fe
        WHERE fe.face_id = f.id
    )
);


-- ==========================================
-- 7. ВЛОЖЕННЫЙ SELECT
-- Сотрудники, у которых нет успешных проверок
-- ==========================================

SELECT
    id,
    first_name,
    last_name,
    email
FROM app_user u
WHERE NOT EXISTS (
    SELECT 1
    FROM access_log al
    JOIN access_log_status als ON als.id = al.status_id
    WHERE al.user_id = u.id
      AND als.name = 'Confirmed'
);

-- ==========================================
-- 8. CREATE TABLE
-- Создание таблицы для отчётов о проверках
-- ==========================================

CREATE TABLE IF NOT EXISTS access_log_report AS
SELECT
    al.id AS access_log_id,
    al.timestamp,
    ap.name AS access_point_name,
    als.name AS status_name,
    u.first_name,
    u.last_name,
    al.similarity_score
FROM access_log al
JOIN access_point ap ON al.access_point_id = ap.id
JOIN access_log_status als ON al.status_id = als.id
LEFT JOIN app_user u ON al.user_id = u.id
WITH NO DATA;


-- ==========================================
-- 9. DELETE
-- Удаление тестовой учётной записи
-- ==========================================

BEGIN;

DELETE FROM account
WHERE username = 'demo_delete_me'
RETURNING *;

ROLLBACK;


-- ==========================================
-- 10. UPDATE
-- Изменение данных сотрудника
-- ==========================================

BEGIN;

UPDATE app_user
SET
    is_active = FALSE
WHERE email = 'demo-update@example.com'
RETURNING *;

ROLLBACK;
