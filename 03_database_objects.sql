BEGIN;

-- Объединённые сведения о договорных поставках для отдельной формы клиента.
CREATE OR REPLACE VIEW public.v_contract_supplies AS
SELECT
    c.contract_number,
    c.supplier_code,
    c.signed_on,
    p.part_code,
    p.part_type,
    p.part_name,
    s.unit_of_measure,
    s.supply_start_on,
    s.supply_end_on,
    s.planned_quantity,
    s.unit_price,
    p.planned_unit_price,
    s.planned_quantity * s.unit_price AS planned_line_total
FROM public.part_supplies AS s
JOIN public.contracts AS c ON c.contract_number = s.contract_number
JOIN public.parts AS p ON p.part_code = s.part_code;

-- SELECT public.contract_total(1);
-- Для отсутствующего договора или договора без поставок результат равен нулю.
CREATE OR REPLACE FUNCTION public.contract_total(p_contract_number bigint)
RETURNS numeric
LANGUAGE sql
STABLE
AS $$
    SELECT COALESCE(SUM(v.planned_line_total), 0::numeric)
    FROM public.v_contract_supplies AS v
    WHERE v.contract_number = p_contract_number;
$$;
3
-- SELECT * FROM public.get_contract_supplies(1);
-- Для отсутствующего договора возвращается пустой набор строк.
CREATE OR REPLACE FUNCTION public.get_contract_supplies(p_contract_number bigint)
RETURNS TABLE (
    contract_number bigint,
    supplier_code text,
    signed_on date,
    part_code text,
    part_type text,
    part_name text,
    unit_of_measure text,
    supply_start_on date,
    supply_end_on date,
    planned_quantity numeric,
    unit_price numeric,
    planned_unit_price numeric,
    planned_line_total numeric
)
LANGUAGE sql
STABLE
AS $$
    SELECT
        v.contract_number,
        v.supplier_code,
        v.signed_on,
        v.part_code,
        v.part_type,
        v.part_name,
        v.unit_of_measure,
        v.supply_start_on,
        v.supply_end_on,
        v.planned_quantity,
        v.unit_price,
        v.planned_unit_price,
        v.planned_line_total
    FROM public.v_contract_supplies AS v
    WHERE v.contract_number = p_contract_number
    ORDER BY v.part_code;
$$;

-- CALL public.get_contract_summary(1, NULL, NULL);
-- Для отсутствующего договора или договора без поставок оба значения равны нулю.
CREATE OR REPLACE PROCEDURE public.get_contract_summary(
    IN p_contract_number bigint,
    OUT supply_count bigint,
    OUT total_cost numeric
)
LANGUAGE plpgsql
AS $$
BEGIN
    SELECT COUNT(*), public.contract_total(p_contract_number)
    INTO supply_count, total_cost
    FROM public.part_supplies AS s
    WHERE s.contract_number = p_contract_number;
END;
$$;

COMMIT;
