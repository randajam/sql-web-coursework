// Описание моделей данных

namespace Coursework9;

public sealed class Contract
{
    public long ContractNumber { get; set; }
    public string SupplierCode { get; set; } = "";
    public DateOnly SignedOn { get; set; }
    public ICollection<PartSupply> Supplies { get; set; } = new List<PartSupply>();
}

public sealed class Part
{
    public string PartCode { get; set; } = "";
    public string PartType { get; set; } = "";
    public string PartName { get; set; } = "";
    public string UnitOfMeasure { get; set; } = "шт.";
    public decimal PlannedUnitPrice { get; set; }
    public ICollection<PartSupply> Supplies { get; set; } = new List<PartSupply>();
}

public sealed class PartSupply
{
    public long ContractNumber { get; set; }
    public string PartCode { get; set; } = "";
    public string UnitOfMeasure { get; set; } = null!;
    public DateOnly SupplyStartOn { get; set; }
    public DateOnly SupplyEndOn { get; set; }
    public decimal PlannedQuantity { get; set; }
    public decimal UnitPrice { get; set; }
    public Contract Contract { get; set; } = null!;
    public Part Part { get; set; } = null!;
}

public sealed class ContractSupplyRow
{
    public long ContractNumber { get; set; }
    public string SupplierCode { get; set; } = "";
    public DateOnly SignedOn { get; set; }
    public string PartCode { get; set; } = "";
    public string PartType { get; set; } = "";
    public string PartName { get; set; } = "";
    public string UnitOfMeasure { get; set; } = "";
    public DateOnly SupplyStartOn { get; set; }
    public DateOnly SupplyEndOn { get; set; }
    public decimal PlannedQuantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal PlannedUnitPrice { get; set; }
    public decimal PlannedLineTotal { get; set; }
}
