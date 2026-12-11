BEGIN;

SET LOCAL search_path TO public;

-- Префикс DEMO9 выделен для учебных данных. При повторном запуске
-- существующие строки сохраняются, а недостающие добавляются.
INSERT INTO parts (
    part_code, part_type, part_name, unit_of_measure, planned_unit_price
)
VALUES
    ('DEMO9-BEARING', 'покупная', 'Подшипник', 'шт.', 115.00),
    ('DEMO9-BUSHING', 'покупная', 'Набор втулок', 'компл.', 105.00),
    ('DEMO9-GEAR', 'покупная', 'Шестерня', 'шт.', 140.00),
    ('DEMO9-HOUSING', 'собственного производства', 'Корпус', 'шт.', 300.00),
    ('DEMO9-SHAFT', 'собственного производства', 'Вал', 'шт.', 80.00)
ON CONFLICT (part_code) DO NOTHING;

-- Номера договоров включают год и выделены в отрицательном диапазоне,
-- поэтому их вставка не меняет счётчик обычных договоров.
WITH fixture_year AS (
    SELECT EXTRACT(YEAR FROM CURRENT_DATE)::integer AS demo_year
)
INSERT INTO contracts (contract_number, supplier_code, signed_on)
SELECT -(demo_year::bigint * 1000 + 900 + fixture.contract_slot),
       fixture.supplier_code,
       fixture.signed_on
FROM fixture_year
CROSS JOIN LATERAL (
    VALUES
        (1, 'DEMO9-SUP-01', make_date(demo_year, 4, 10)),
        (2, 'DEMO9-SUP-01', make_date(demo_year, 5, 1)),
        (3, 'DEMO9-SUP-02', make_date(demo_year, 5, 5)),
        (4, 'DEMO9-SUP-03', make_date(demo_year, 5, 20)),
        (5, 'DEMO9-SUP-02', make_date(demo_year, 10, 1)),
        (6, 'DEMO9-SUP-04', make_date(demo_year - 1, 12, 15)),
        (7, 'DEMO9-SUP-05', make_date(demo_year + 1, 1, 12))
) AS fixture(contract_slot, supplier_code, signed_on)
ON CONFLICT (contract_number) DO NOTHING;

-- Единицу измерения подставляет триггер из справочника деталей.
WITH fixture_year AS (
    SELECT EXTRACT(YEAR FROM CURRENT_DATE)::integer AS demo_year
)
INSERT INTO part_supplies (
    contract_number, part_code, supply_start_on, supply_end_on,
    planned_quantity, unit_price
)
SELECT contract.contract_number,
       fixture.part_code,
       fixture.supply_start_on,
       fixture.supply_end_on,
       fixture.planned_quantity,
       fixture.unit_price
FROM fixture_year
CROSS JOIN LATERAL (
    VALUES
        (1, 'DEMO9-BEARING', make_date(demo_year, 4, 11), make_date(demo_year, 4, 29), 120, 125.00),
        (1, 'DEMO9-BUSHING', make_date(demo_year, 5, 3), make_date(demo_year, 5, 20), 150, 110.00),
        (1, 'DEMO9-GEAR', make_date(demo_year, 6, 3), make_date(demo_year, 6, 25), 130, 160.00),
        (1, 'DEMO9-HOUSING', make_date(demo_year, 5, 11), make_date(demo_year, 6, 15), 180, 265.00),

        (2, 'DEMO9-BEARING', make_date(demo_year, 5, 6), make_date(demo_year, 5, 18), 100, 128.00),
        (2, 'DEMO9-BUSHING', make_date(demo_year, 6, 2), make_date(demo_year, 6, 8), 110, 108.00),
        (2, 'DEMO9-GEAR', make_date(demo_year, 9, 10), make_date(demo_year, 9, 24), 125, 165.00),

        (3, 'DEMO9-BEARING', make_date(demo_year, 5, 10), make_date(demo_year, 5, 22), 130, 120.00),
        (3, 'DEMO9-GEAR', make_date(demo_year, 5, 10), make_date(demo_year, 5, 27), 170, 155.00),
        (3, 'DEMO9-SHAFT', make_date(demo_year, 8, 8), make_date(demo_year, 8, 30), 90, 75.00),

        (4, 'DEMO9-BEARING', make_date(demo_year, 5, 25), make_date(demo_year, 6, 1), 110, 100.00),
        (4, 'DEMO9-BUSHING', make_date(demo_year, 6, 6), make_date(demo_year, 6, 15), 115, 112.00),
        (4, 'DEMO9-GEAR', make_date(demo_year, 6, 20), make_date(demo_year, 6, 30), 120, 158.00),
        (4, 'DEMO9-HOUSING', make_date(demo_year, 6, 10), make_date(demo_year, 6, 21), 30, 250.00),

        (5, 'DEMO9-BEARING', make_date(demo_year, 12, 28), make_date(demo_year + 1, 1, 3), 140, 130.00),
        (5, 'DEMO9-GEAR', make_date(demo_year, 12, 10), make_date(demo_year, 12, 31), 90, 150.00),

        (6, 'DEMO9-BEARING', make_date(demo_year - 1, 12, 28), make_date(demo_year, 1, 4), 80, 119.00),
        (6, 'DEMO9-BUSHING', make_date(demo_year, 1, 1), make_date(demo_year, 1, 10), 105, 107.00),

        (7, 'DEMO9-BEARING', make_date(demo_year + 1, 2, 1), make_date(demo_year + 1, 2, 3), 150, 135.00),
        (7, 'DEMO9-BUSHING', make_date(demo_year + 1, 2, 5), make_date(demo_year + 1, 2, 9), 170, 117.00),
        (7, 'DEMO9-GEAR', make_date(demo_year + 1, 3, 11), make_date(demo_year + 1, 3, 20), 160, 175.00)
) AS fixture(contract_slot, part_code, supply_start_on, supply_end_on, planned_quantity, unit_price)
JOIN contracts AS contract
    ON contract.contract_number = -(demo_year::bigint * 1000 + 900 + fixture.contract_slot)
    AND contract.supplier_code LIKE 'DEMO9-SUP-%'
ON CONFLICT (contract_number, part_code) DO NOTHING;

COMMIT;
