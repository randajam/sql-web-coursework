using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Coursework9;

public sealed record Task1Row(string SupplierCode, string PartName, decimal Price, decimal AnnualPlan);

public sealed record Task2Row(
    string SupplierCode,
    long ContractNumber,
    string PartName,
    decimal PlannedQuantity,
    decimal SharePercent,
    decimal MinUnitPrice);

public sealed record ContractSummary(long SupplyCount, decimal TotalCost);

public sealed class CourseworkQueries
{
    private const decimal MinimumSupplyPlan = 100;
    private const string PurchasedPartType = "покупная";

    private const string Task1Sql = """
        WITH year_bounds AS (
            SELECT make_date($1, 1, 1) AS year_start,
                   make_date($1, 5, 1) AS cutoff,
                   make_date($1 + 1, 1, 1) AS next_year_start
        )
        SELECT s.supplier_code, s.part_name, s.unit_price AS price,
               s.planned_quantity AS annual_plan
        FROM public.v_contract_supplies AS s
        CROSS JOIN year_bounds AS y
        WHERE s.signed_on > y.cutoff
          AND s.signed_on < y.next_year_start
          AND s.supply_start_on >= y.year_start
          AND s.supply_end_on < y.next_year_start
        ORDER BY s.contract_number, s.part_code
        """;

    private const string Task2Sql = """
        SELECT s.supplier_code, s.contract_number, s.part_name, s.planned_quantity,
               round(100 * s.planned_quantity / sum(s.planned_quantity) OVER same_part, 2) AS share_percent,
               min(s.unit_price) OVER same_part AS min_unit_price
        FROM public.v_contract_supplies AS s
        WINDOW same_part AS (PARTITION BY s.part_code)
        ORDER BY s.contract_number, s.part_code
        """;

    private const string Task3Sql = """
        SELECT c.contract_number, c.supplier_code, c.signed_on
        FROM public.contracts AS c
        WHERE NOT EXISTS (
            SELECT 1
            FROM public.parts AS p
            WHERE p.part_type = $1
              AND NOT EXISTS (
                  SELECT 1
                  FROM public.part_supplies AS s
                  WHERE s.contract_number = c.contract_number
                    AND s.part_code = p.part_code
                    AND s.planned_quantity > $2
              )
        )
        ORDER BY c.contract_number
        """;

    private readonly DbContextOptions<Coursework9Context> _options;
    private readonly NpgsqlDataSource _dataSource;

    public CourseworkQueries(DbContextOptions<Coursework9Context> options, NpgsqlDataSource dataSource)
    {
        _options = options;
        _dataSource = dataSource;
    }

    public async Task<List<Task1Row>> GetTask1SqlAsync(int year)
    {
        ValidateYear(year);
        await using var command = _dataSource.CreateCommand(Task1Sql);
        command.Parameters.Add(new NpgsqlParameter { Value = year });
        return await ReadRowsAsync(command, static reader => new Task1Row(
            reader.GetString(0), reader.GetString(1), reader.GetDecimal(2), reader.GetDecimal(3)));
    }

    public async Task<List<Task1Row>> GetTask1ObjectsAsync(int year)
    {
        ValidateYear(year);
        var cutoff = new DateOnly(year, 5, 1);

        await using var context = new Coursework9Context(_options);
        var supplies = await context.PartSupplies
            .AsNoTracking()
            .Include(supply => supply.Contract)
            .Include(supply => supply.Part)
            .ToListAsync();

        return supplies
            .Where(supply => supply.Contract.SignedOn.Year == year
                && supply.Contract.SignedOn > cutoff
                && supply.SupplyStartOn.Year == year
                && supply.SupplyEndOn.Year == year)
            .OrderBy(supply => supply.ContractNumber)
            .ThenBy(supply => supply.PartCode, StringComparer.Ordinal)
            .Select(supply => new Task1Row(
                supply.Contract.SupplierCode, supply.Part.PartName, supply.UnitPrice, supply.PlannedQuantity))
            .ToList();
    }

    public async Task<List<Task2Row>> GetTask2Async()
    {
        await using var command = _dataSource.CreateCommand(Task2Sql);
        return await ReadRowsAsync(command, static reader => new Task2Row(
            reader.GetString(0), reader.GetInt64(1), reader.GetString(2),
            reader.GetDecimal(3), reader.GetDecimal(4), reader.GetDecimal(5)));
    }

    public async Task<List<Contract>> GetTask3SqlAsync()
    {
        await using var command = _dataSource.CreateCommand(Task3Sql);
        command.Parameters.Add(new NpgsqlParameter { Value = PurchasedPartType });
        command.Parameters.Add(new NpgsqlParameter { Value = MinimumSupplyPlan });
        return await ReadRowsAsync(command, static reader => new Contract
        {
            ContractNumber = reader.GetInt64(0),
            SupplierCode = reader.GetString(1),
            SignedOn = reader.GetFieldValue<DateOnly>(2)
        });
    }

    public async Task<List<Contract>> GetTask3RecordsAsync()
    {
        await using var context = new Coursework9Context(_options);
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead);
        var contracts = await context.Contracts.AsNoTracking().OrderBy(contract => contract.ContractNumber).ToListAsync();
        var parts = await context.Parts.AsNoTracking().ToListAsync();
        var supplies = await context.PartSupplies.AsNoTracking().ToListAsync();
        await transaction.CommitAsync();

        var purchasedPartCodes = parts
            .Where(part => part.PartType == PurchasedPartType)
            .Select(part => part.PartCode)
            .ToList();
        var qualifyingSupplies = supplies
            .Where(supply => supply.PlannedQuantity > MinimumSupplyPlan)
            .Select(supply => (supply.ContractNumber, supply.PartCode))
            .ToHashSet();

        var result = new List<Contract>();
        foreach (var contract in contracts)
        {
            var hasAllPurchasedParts = true;
            foreach (var partCode in purchasedPartCodes)
            {
                if (!qualifyingSupplies.Contains((contract.ContractNumber, partCode)))
                {
                    hasAllPurchasedParts = false;
                    break;
                }
            }

            if (hasAllPurchasedParts)
                result.Add(contract);
        }

        return result;
    }

    public async Task<ContractSummary> GetSummaryAsync(long contractNumber)
    {
        await using var command = _dataSource.CreateCommand("CALL public.get_contract_summary($1, NULL, NULL)");
        command.Parameters.Add(new NpgsqlParameter { Value = contractNumber });
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            throw new InvalidOperationException("Процедура не вернула сводку по договору.");

        return new ContractSummary(reader.GetInt64(0), reader.GetDecimal(1));
    }

    private static void ValidateYear(int year)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(year, DateOnly.MinValue.Year);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(year, DateOnly.MaxValue.Year);
    }

    private static async Task<List<T>> ReadRowsAsync<T>(NpgsqlCommand command, Func<NpgsqlDataReader, T> readRow)
    {
        var rows = new List<T>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            rows.Add(readRow(reader));

        return rows;
    }
}
