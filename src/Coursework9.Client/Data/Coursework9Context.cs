// Описание связи между моделями данных и существующими БД

using Microsoft.EntityFrameworkCore;

namespace Coursework9;

public sealed class Coursework9Context(DbContextOptions<Coursework9Context> options)
    : DbContext(options)
{
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<Part> Parts => Set<Part>();
    public DbSet<PartSupply> PartSupplies => Set<PartSupply>();
    public DbSet<ContractSupplyRow> ContractSupplyRows => Set<ContractSupplyRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Contract>(entity =>
        {
            entity.ToTable("contracts", "public");
            entity.HasKey(contract => contract.ContractNumber);
            entity.Property(contract => contract.ContractNumber)
                .HasColumnName("contract_number").HasColumnType("bigint").UseIdentityByDefaultColumn();
            entity.Property(contract => contract.SupplierCode)
                .HasColumnName("supplier_code").HasColumnType("text");
            entity.Property(contract => contract.SignedOn)
                .HasColumnName("signed_on").HasColumnType("date");
        });

        modelBuilder.Entity<Part>(entity =>
        {
            entity.ToTable("parts", "public");
            entity.HasKey(part => part.PartCode);
            entity.Property(part => part.PartCode).HasColumnName("part_code").HasColumnType("text");
            entity.Property(part => part.PartType).HasColumnName("part_type").HasColumnType("text");
            entity.Property(part => part.PartName).HasColumnName("part_name").HasColumnType("text");
            entity.Property(part => part.UnitOfMeasure)
                .HasColumnName("unit_of_measure").HasColumnType("text").HasDefaultValue("шт.");
            entity.Property(part => part.PlannedUnitPrice)
                .HasColumnName("planned_unit_price").HasColumnType("numeric(12,2)");
        });

        modelBuilder.Entity<PartSupply>(entity =>
        {
            entity.ToTable("part_supplies", "public");
            entity.HasKey(supply => new { supply.ContractNumber, supply.PartCode });
            entity.Property(supply => supply.ContractNumber)
                .HasColumnName("contract_number").HasColumnType("bigint");
            entity.Property(supply => supply.PartCode).HasColumnName("part_code").HasColumnType("text");
            entity.Property(supply => supply.UnitOfMeasure)
                .HasColumnName("unit_of_measure").HasColumnType("text").ValueGeneratedOnAdd();
            entity.Property(supply => supply.SupplyStartOn)
                .HasColumnName("supply_start_on").HasColumnType("date");
            entity.Property(supply => supply.SupplyEndOn)
                .HasColumnName("supply_end_on").HasColumnType("date");
            entity.Property(supply => supply.PlannedQuantity)
                .HasColumnName("planned_quantity").HasColumnType("numeric(14,3)");
            entity.Property(supply => supply.UnitPrice)
                .HasColumnName("unit_price").HasColumnType("numeric(12,2)");

            entity.HasOne(supply => supply.Contract)
                .WithMany(contract => contract.Supplies)
                .HasForeignKey(supply => supply.ContractNumber)
                .OnDelete(DeleteBehavior.ClientNoAction);
            entity.HasOne(supply => supply.Part)
                .WithMany(part => part.Supplies)
                .HasForeignKey(supply => supply.PartCode)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ContractSupplyRow>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("v_contract_supplies", "public");
            entity.Property(row => row.ContractNumber)
                .HasColumnName("contract_number").HasColumnType("bigint");
            entity.Property(row => row.SupplierCode).HasColumnName("supplier_code").HasColumnType("text");
            entity.Property(row => row.SignedOn).HasColumnName("signed_on").HasColumnType("date");
            entity.Property(row => row.PartCode).HasColumnName("part_code").HasColumnType("text");
            entity.Property(row => row.PartType).HasColumnName("part_type").HasColumnType("text");
            entity.Property(row => row.PartName).HasColumnName("part_name").HasColumnType("text");
            entity.Property(row => row.UnitOfMeasure)
                .HasColumnName("unit_of_measure").HasColumnType("text");
            entity.Property(row => row.SupplyStartOn)
                .HasColumnName("supply_start_on").HasColumnType("date");
            entity.Property(row => row.SupplyEndOn)
                .HasColumnName("supply_end_on").HasColumnType("date");
            entity.Property(row => row.PlannedQuantity)
                .HasColumnName("planned_quantity").HasColumnType("numeric(14,3)");
            entity.Property(row => row.UnitPrice).HasColumnName("unit_price").HasColumnType("numeric(12,2)");
            entity.Property(row => row.PlannedUnitPrice)
                .HasColumnName("planned_unit_price").HasColumnType("numeric(12,2)");
            entity.Property(row => row.PlannedLineTotal)
                .HasColumnName("planned_line_total").HasColumnType("numeric");
        });
    }
}
