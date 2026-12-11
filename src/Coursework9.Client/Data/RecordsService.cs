using Microsoft.EntityFrameworkCore;

namespace Coursework9;

public sealed class RecordsService(DbContextOptions<Coursework9Context> options)
{
    public async Task<List<Contract>> GetContractsAsync()
    {
        await using var db = new Coursework9Context(options);
        return await db.Contracts.AsNoTracking()
            .OrderByDescending(contract => contract.SignedOn)
            .ThenBy(contract => contract.ContractNumber)
            .ToListAsync();
    }

    public async Task<List<Part>> GetPartsAsync()
    {
        await using var db = new Coursework9Context(options);
        return await db.Parts.AsNoTracking()
            .OrderBy(part => part.PartCode)
            .ToListAsync();
    }

    public async Task<List<PartSupply>> GetSuppliesAsync(long? contractNumber = null)
    {
        await using var db = new Coursework9Context(options);
        IQueryable<PartSupply> query = db.PartSupplies.AsNoTracking().Include(supply => supply.Part);
        if (contractNumber.HasValue)
        {
            query = query.Where(supply => supply.ContractNumber == contractNumber.Value);
        }

        return await query.OrderBy(supply => supply.ContractNumber)
            .ThenBy(supply => supply.PartCode)
            .ToListAsync();
    }

    public async Task<List<ContractSupplyRow>> GetViewAsync()
    {
        await using var db = new Coursework9Context(options);
        return await db.ContractSupplyRows.AsNoTracking()
            .OrderBy(row => row.ContractNumber)
            .ThenBy(row => row.PartCode)
            .ToListAsync();
    }

    public async Task SaveContractAsync(Contract input, bool isNew)
    {
        await using var db = new Coursework9Context(options);
        var contract = isNew
            ? new Contract { ContractNumber = input.ContractNumber }
            : await db.Contracts.FindAsync(input.ContractNumber)
                ?? throw new InvalidOperationException("Договор больше не существует.");

        contract.SupplierCode = input.SupplierCode;
        contract.SignedOn = input.SignedOn;
        if (isNew)
        {
            db.Contracts.Add(contract);
        }

        await db.SaveChangesAsync();
        input.ContractNumber = contract.ContractNumber;
    }

    public async Task SavePartAsync(Part input, bool isNew)
    {
        await using var db = new Coursework9Context(options);
        var part = isNew
            ? new Part { PartCode = input.PartCode }
            : await db.Parts.FindAsync(input.PartCode)
                ?? throw new InvalidOperationException("Деталь больше не существует.");

        part.PartType = input.PartType;
        part.PartName = input.PartName;
        part.UnitOfMeasure = input.UnitOfMeasure;
        part.PlannedUnitPrice = input.PlannedUnitPrice;
        if (isNew)
        {
            db.Parts.Add(part);
        }

        await db.SaveChangesAsync();
    }

    public async Task SaveSupplyAsync(PartSupply input, bool isNew)
    {
        await using var db = new Coursework9Context(options);
        var supply = isNew
            ? new PartSupply { ContractNumber = input.ContractNumber, PartCode = input.PartCode }
            : await db.PartSupplies.FindAsync(input.ContractNumber, input.PartCode)
                ?? throw new InvalidOperationException("Поставка больше не существует.");

        if (!string.IsNullOrWhiteSpace(input.UnitOfMeasure))
        {
            supply.UnitOfMeasure = input.UnitOfMeasure;
        }
        supply.SupplyStartOn = input.SupplyStartOn;
        supply.SupplyEndOn = input.SupplyEndOn;
        supply.PlannedQuantity = input.PlannedQuantity;
        supply.UnitPrice = input.UnitPrice;
        if (isNew)
        {
            db.PartSupplies.Add(supply);
        }

        await db.SaveChangesAsync();
        input.UnitOfMeasure = supply.UnitOfMeasure;
    }

    public async Task DeleteContractAsync(long contractNumber)
    {
        await using var db = new Coursework9Context(options);
        // Удаление строк поставок выполнит триггер PostgreSQL.
        await db.Contracts.Where(contract => contract.ContractNumber == contractNumber).ExecuteDeleteAsync();
    }

    public async Task DeletePartAsync(string partCode)
    {
        await using var db = new Coursework9Context(options);
        await db.Parts.Where(part => part.PartCode == partCode).ExecuteDeleteAsync();
    }

    public async Task DeleteSupplyAsync(long contractNumber, string partCode)
    {
        await using var db = new Coursework9Context(options);
        await db.PartSupplies
            .Where(supply => supply.ContractNumber == contractNumber && supply.PartCode == partCode)
            .ExecuteDeleteAsync();
    }
}
