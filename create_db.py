# -*- coding: utf-8 -*-
# Скрипт создания базы данных складского учёта
# Запускать в pgAdmin4: Tools -> Query Tool -> открыть файл -> Execute
# Или через psycopg2: pip install psycopg2-binary  ->  python create_db.py

import psycopg2
from psycopg2.extensions import ISOLATION_LEVEL_AUTOCOMMIT

HOST     = "localhost"
PORT     = 5432
USER     = "postgres"
PASSWORD = "12345"
DB_NAME  = "warehouse_db"

# ── 1. Создаём БД ─────────────────────────────────────────────────────────────
def create_database():
    conn = psycopg2.connect(host=HOST, port=PORT, user=USER, password=PASSWORD, dbname="postgres")
    conn.set_isolation_level(ISOLATION_LEVEL_AUTOCOMMIT)
    cur = conn.cursor()
    cur.execute(f"SELECT 1 FROM pg_catalog.pg_database WHERE datname = '{DB_NAME}'")
    if not cur.fetchone():
        cur.execute(f"CREATE DATABASE {DB_NAME} ENCODING 'UTF8'")
        print(f"База данных '{DB_NAME}' создана.")
    else:
        print(f"База данных '{DB_NAME}' уже существует.")
    cur.close()
    conn.close()

# ── 2. DDL ────────────────────────────────────────────────────────────────────
DDL = """
-- Зоны склада
CREATE TABLE IF NOT EXISTS zones (
    id          SERIAL PRIMARY KEY,
    name        VARCHAR(100) NOT NULL,
    description TEXT
);

-- Адресные ячейки хранения
CREATE TABLE IF NOT EXISTS cells (
    id           SERIAL PRIMARY KEY,
    zone_id      INTEGER NOT NULL REFERENCES zones(id) ON DELETE CASCADE,
    code         VARCHAR(20) NOT NULL UNIQUE,   -- например А-01-01
    max_capacity INTEGER NOT NULL DEFAULT 100,
    cell_type    VARCHAR(50) DEFAULT 'standard' -- standard, cold, large
);

-- Справочник товаров
CREATE TABLE IF NOT EXISTS products (
    id          SERIAL PRIMARY KEY,
    name        VARCHAR(200) NOT NULL,
    barcode     VARCHAR(50) UNIQUE,
    unit        VARCHAR(20) NOT NULL DEFAULT 'шт',
    has_expiry  BOOLEAN NOT NULL DEFAULT FALSE
);

-- Партии товаров в ячейках (основа FIFO/FEFO)
CREATE TABLE IF NOT EXISTS batches (
    id            SERIAL PRIMARY KEY,
    product_id    INTEGER NOT NULL REFERENCES products(id),
    cell_id       INTEGER NOT NULL REFERENCES cells(id),
    batch_number  VARCHAR(50),
    quantity      INTEGER NOT NULL DEFAULT 0 CHECK (quantity >= 0),
    received_date DATE NOT NULL DEFAULT CURRENT_DATE,
    expiry_date   DATE,
    is_active     BOOLEAN NOT NULL DEFAULT TRUE
);

-- Журнал движений
CREATE TABLE IF NOT EXISTS movements (
    id              SERIAL PRIMARY KEY,
    batch_id        INTEGER NOT NULL REFERENCES batches(id),
    movement_type   VARCHAR(30) NOT NULL,  -- receipt, shipment, transfer, inventory_adj
    quantity        INTEGER NOT NULL,
    movement_date   TIMESTAMP NOT NULL DEFAULT NOW(),
    operator        VARCHAR(100),
    notes           TEXT
);

-- Сессии инвентаризации
CREATE TABLE IF NOT EXISTS inventory_sessions (
    id           SERIAL PRIMARY KEY,
    session_date DATE NOT NULL DEFAULT CURRENT_DATE,
    operator     VARCHAR(100),
    status       VARCHAR(20) NOT NULL DEFAULT 'open'  -- open, closed
);

-- Строки инвентаризации
CREATE TABLE IF NOT EXISTS inventory_items (
    id           SERIAL PRIMARY KEY,
    session_id   INTEGER NOT NULL REFERENCES inventory_sessions(id),
    cell_id      INTEGER NOT NULL REFERENCES cells(id),
    product_id   INTEGER NOT NULL REFERENCES products(id),
    expected_qty INTEGER NOT NULL DEFAULT 0,
    actual_qty   INTEGER NOT NULL DEFAULT 0,
    discrepancy  INTEGER GENERATED ALWAYS AS (actual_qty - expected_qty) STORED
);
"""

# ── 3. Тестовые данные ────────────────────────────────────────────────────────
SEED = """
-- Зоны
INSERT INTO zones (name, description) VALUES
    ('Зона A', 'Основное хранение сухих товаров'),
    ('Зона B', 'Хранение крупногабаритных товаров'),
    ('Зона C', 'Холодильная зона'),
    ('Зона D', 'Зона карантина и возвратов')
ON CONFLICT DO NOTHING;

-- Ячейки (по 3 на зону для примера)
INSERT INTO cells (zone_id, code, max_capacity, cell_type) VALUES
    (1, 'A-01-01', 200, 'standard'),
    (1, 'A-01-02', 200, 'standard'),
    (1, 'A-02-01', 200, 'standard'),
    (2, 'B-01-01', 500, 'large'),
    (2, 'B-01-02', 500, 'large'),
    (3, 'C-01-01', 100, 'cold'),
    (3, 'C-01-02', 100, 'cold'),
    (4, 'D-01-01', 150, 'standard'),
    (4, 'D-01-02', 150, 'standard')
ON CONFLICT DO NOTHING;

-- Товары
INSERT INTO products (name, barcode, unit, has_expiry) VALUES
    ('Молоко 1л',        '4607089090011', 'шт',  TRUE),
    ('Сахар 1кг',        '4607123450022', 'кг',  FALSE),
    ('Масло сливочное',  '4607654320033', 'шт',  TRUE),
    ('Мука пшеничная 1кг','4607999110044','кг',  FALSE),
    ('Кефир 0,5л',       '4607089090055', 'шт',  TRUE),
    ('Гречка 900г',      '4607321650066', 'шт',  FALSE),
    ('Рис 1кг',          '4607112230077', 'шт',  FALSE),
    ('Сок апельсиновый', '4607445560088', 'шт',  TRUE)
ON CONFLICT DO NOTHING;

-- Партии (для демонстрации FIFO/FEFO)
INSERT INTO batches (product_id, cell_id, batch_number, quantity, received_date, expiry_date) VALUES
    (1, 6, 'BATCH-001', 80,  '2026-04-01', '2026-05-10'),
    (1, 6, 'BATCH-002', 60,  '2026-04-10', '2026-05-20'),
    (2, 1, 'BATCH-003', 150, '2026-03-15', NULL),
    (2, 1, 'BATCH-004', 100, '2026-04-05', NULL),
    (3, 7, 'BATCH-005', 50,  '2026-04-12', '2026-05-15'),
    (4, 2, 'BATCH-006', 200, '2026-03-20', NULL),
    (5, 6, 'BATCH-007', 40,  '2026-04-08', '2026-05-08'),
    (6, 3, 'BATCH-008', 120, '2026-03-10', NULL),
    (7, 4, 'BATCH-009', 300, '2026-03-25', NULL),
    (8, 7, 'BATCH-010', 35,  '2026-04-15', '2026-07-01')
ON CONFLICT DO NOTHING;

-- Движения (приход)
INSERT INTO movements (batch_id, movement_type, quantity, movement_date, operator) VALUES
    (1,  'receipt', 80,  '2026-04-01 09:00', 'Иванов И.И.'),
    (2,  'receipt', 60,  '2026-04-10 10:00', 'Иванов И.И.'),
    (3,  'receipt', 150, '2026-03-15 08:30', 'Петрова А.С.'),
    (4,  'receipt', 100, '2026-04-05 09:15', 'Петрова А.С.'),
    (5,  'receipt', 50,  '2026-04-12 11:00', 'Сидоров В.П.'),
    (6,  'receipt', 200, '2026-03-20 08:00', 'Иванов И.И.'),
    (7,  'receipt', 40,  '2026-04-08 10:30', 'Петрова А.С.'),
    (8,  'receipt', 120, '2026-03-10 09:00', 'Сидоров В.П.'),
    (9,  'receipt', 300, '2026-03-25 08:45', 'Иванов И.И.'),
    (10, 'receipt', 35,  '2026-04-15 11:30', 'Петрова А.С.');

-- Движения (отгрузки)
INSERT INTO movements (batch_id, movement_type, quantity, movement_date, operator, notes) VALUES
    (1, 'shipment', 20, '2026-04-20 14:00', 'Сидоров В.П.', 'FIFO: ранняя партия'),
    (3, 'shipment', 30, '2026-04-18 13:00', 'Иванов И.И.',  'FIFO: ранняя партия'),
    (8, 'shipment', 25, '2026-04-22 15:00', 'Петрова А.С.', 'FIFO: ранняя партия');

-- Сессия инвентаризации
INSERT INTO inventory_sessions (session_date, operator, status) VALUES
    ('2026-04-30', 'Сидоров В.П.', 'closed');

-- Строки инвентаризации
INSERT INTO inventory_items (session_id, cell_id, product_id, expected_qty, actual_qty) VALUES
    (1, 6, 1, 120, 118),
    (1, 1, 2, 220, 220),
    (1, 7, 3, 50,  49),
    (1, 6, 5, 40,  38);
"""

# ── 4. Запуск ─────────────────────────────────────────────────────────────────
def main():
    create_database()
    conn = psycopg2.connect(host=HOST, port=PORT, user=USER, password=PASSWORD, dbname=DB_NAME)
    conn.autocommit = True
    cur = conn.cursor()
    cur.execute(DDL)
    print("Таблицы созданы.")
    cur.execute(SEED)
    print("Тестовые данные вставлены.")
    cur.close()
    conn.close()
    print("Готово. Подключитесь к warehouse_db в pgAdmin4 для просмотра данных.")

if __name__ == "__main__":
    main()
