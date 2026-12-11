using System.Globalization;
using Avalonia.Controls;
using Avalonia.Data;

namespace Coursework9;

internal static class Ui
{
    private static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");

    internal static void SetColumns(DataGrid table, IEnumerable<DataGridColumn> columns)
    {
        table.ItemsSource = null;
        table.Columns.Clear();
        foreach (var column in columns)
            table.Columns.Add(column);
    }

    internal static DataGridColumn Column(string label, string property, double width,
        string? format = null, bool expand = false) => new DataGridTextColumn
    {
        Header = label,
        Binding = new ReflectionBinding(property)
        {
            Mode = BindingMode.OneWay,
            StringFormat = format,
            ConverterCulture = Russian
        },
        Width = expand ? new DataGridLength(1, DataGridLengthUnitType.Star) : new DataGridLength(width),
        MinWidth = expand ? width : 64
    };

    internal static DataGridColumn[] ContractColumns() =>
    [
        Column("Договор", nameof(Contract.ContractNumber), 105),
        Column("Поставщик", nameof(Contract.SupplierCode), 105, expand: true),
        Column("Заключён", nameof(Contract.SignedOn), 135, "{0:dd.MM.yyyy}")
    ];

    internal static DataGridColumn[] PartColumns() =>
    [
        Column("Код детали", nameof(Part.PartCode), 145),
        Column("Наименование", nameof(Part.PartName), 130, expand: true),
        Column("Тип", nameof(Part.PartType), 180),
        Column("Ед. изм.", nameof(Part.UnitOfMeasure), 85),
        Column("Плановая цена", nameof(Part.PlannedUnitPrice), 135, "{0:N2}")
    ];

    internal static DataGridColumn[] SupplyColumns() =>
    [
        Column("Договор", nameof(PartSupply.ContractNumber), 105),
        Column("Деталь", $"{nameof(PartSupply.Part)}.{nameof(Part.PartName)}", 120, expand: true),
        Column("План", nameof(PartSupply.PlannedQuantity), 92, "{0:0.###}"),
        Column("Ед.", nameof(PartSupply.UnitOfMeasure), 70),
        Column("Цена", nameof(PartSupply.UnitPrice), 95, "{0:N2}"),
        Column("Начало", nameof(PartSupply.SupplyStartOn), 100, "{0:dd.MM.yyyy}"),
        Column("Конец", nameof(PartSupply.SupplyEndOn), 100, "{0:dd.MM.yyyy}")
    ];
}
