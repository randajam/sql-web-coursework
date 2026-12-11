using System.Collections;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Coursework9;

public partial class ResultWindows : Window
{
    private Func<Task>? _loadPrimary;
    private Func<Task>? _loadAlternative;
    private bool _loading;

    public ResultWindows()
    {
        InitializeComponent();
    }

    protected void UseTableBrowser(RecordsService records)
    {
        SetHeading("Таблицы базы", "Выбранная таблица базы");
        TablePicker.IsVisible = true;
        RefreshButton.IsVisible = true;
        _loadPrimary = () => TablePicker.SelectedIndex switch
        {
            1 => LoadAsync(async () => await records.GetPartsAsync(), Ui.PartColumns()),
            2 => LoadAsync(async () => await records.GetSuppliesAsync(), Ui.SupplyColumns()),
            _ => LoadAsync(async () => await records.GetContractsAsync(), Ui.ContractColumns())
        };
    }

    protected void UseSuppliesView(RecordsService records)
    {
        const string heading = "Сводное представление поставок";
        SetHeading(heading, "Сводное представление");
        Ui.SetColumns(ResultGrid, SuppliesViewColumns());
        Toolbar.IsVisible = false;
        _loadPrimary = () => LoadAsync(async () => await records.GetViewAsync());
    }

    protected void UseTask(CourseworkQueries queries, int task)
    {
        SetHeading(TaskHeading(task), "Результаты задачи");
        Ui.SetColumns(ResultGrid, TaskColumns(task));
        SqlButton.IsVisible = true;

        switch (task)
        {
            case 1:
                YearLabel.IsVisible = true;
                YearInput.IsVisible = true;
                YearInput.Value = DateTime.Today.Year;
                ObjectsButton.IsVisible = true;
                _loadPrimary = () => LoadAsync(async () => await queries.GetTask1SqlAsync(SelectedYear()));
                _loadAlternative = () => LoadAsync(async () => await queries.GetTask1ObjectsAsync(SelectedYear()));
                break;
            case 2:
                _loadPrimary = () => LoadAsync(async () => await queries.GetTask2Async());
                break;
            default:
                RecordsButton.IsVisible = true;
                _loadPrimary = () => LoadAsync(async () => await queries.GetTask3SqlAsync());
                _loadAlternative = () => LoadAsync(async () => await queries.GetTask3RecordsAsync());
                break;
        }
    }

    private void SetHeading(string title, string tableName)
    {
        Title = title;
        HeadingText.Text = title;
        AutomationProperties.SetName(ResultGrid, tableName);
    }

    private async void OnOpened(object? sender, EventArgs e)
    {
        if (_loadPrimary is not null)
            await _loadPrimary();
    }

    private async void OnPrimaryClick(object? sender, RoutedEventArgs e)
    {
        if (_loadPrimary is not null)
            await _loadPrimary();
    }

    private async void OnAlternativeClick(object? sender, RoutedEventArgs e)
    {
        if (_loadAlternative is not null)
            await _loadAlternative();
    }

    private async void OnTableSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_loadPrimary is not null)
            await _loadPrimary();
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e) => Close();

    private async Task LoadAsync(Func<Task<IList>> getRows, DataGridColumn[]? columns = null)
    {
        if (_loading)
            return;

        _loading = true;
        Toolbar.IsEnabled = false;
        StatusText.Classes.Remove("error");
        StatusText.Text = "Загрузка…";

        try
        {
            if (columns is not null)
                Ui.SetColumns(ResultGrid, columns);

            var rows = await getRows();
            ResultGrid.ItemsSource = rows;
            StatusText.Text = rows.Count == 0 ? "Записей пока нет" : $"Строк: {rows.Count}";
        }
        catch (Exception exception)
        {
            ResultGrid.ItemsSource = null;
            StatusText.Classes.Add("error");
            StatusText.Text = exception.GetBaseException().Message;
        }
        finally
        {
            _loading = false;
            Toolbar.IsEnabled = true;
        }
    }

    private int SelectedYear() => YearInput.Value is { } year && decimal.Truncate(year) == year
        ? (int)year
        : throw new InvalidOperationException("Укажи год целым числом.");

    private static string TaskHeading(int task) => task switch
    {
        1 => "Задача 1. Договоры после 1 мая",
        2 => "Задача 2. Доля и минимальная цена",
        _ => "Задача 3. Все покупные детали"
    };

    private static DataGridColumn[] SuppliesViewColumns() =>
    [
        Ui.Column("Договор", nameof(ContractSupplyRow.ContractNumber), 105),
        Ui.Column("Поставщик", nameof(ContractSupplyRow.SupplierCode), 135),
        Ui.Column("Заключён", nameof(ContractSupplyRow.SignedOn), 115, "{0:dd.MM.yyyy}"),
        Ui.Column("Код детали", nameof(ContractSupplyRow.PartCode), 135),
        Ui.Column("Деталь", nameof(ContractSupplyRow.PartName), 140, expand: true),
        Ui.Column("Тип детали", nameof(ContractSupplyRow.PartType), 210),
        Ui.Column("Начало", nameof(ContractSupplyRow.SupplyStartOn), 100, "{0:dd.MM.yyyy}"),
        Ui.Column("Конец", nameof(ContractSupplyRow.SupplyEndOn), 100, "{0:dd.MM.yyyy}"),
        Ui.Column("План", nameof(ContractSupplyRow.PlannedQuantity), 95, "{0:0.###}"),
        Ui.Column("Ед.", nameof(ContractSupplyRow.UnitOfMeasure), 70),
        Ui.Column("Договорная цена", nameof(ContractSupplyRow.UnitPrice), 135, "{0:N2}"),
        Ui.Column("Плановая цена", nameof(ContractSupplyRow.PlannedUnitPrice), 135, "{0:N2}"),
        Ui.Column("Стоимость", nameof(ContractSupplyRow.PlannedLineTotal), 120, "{0:N2}")
    ];

    private static DataGridColumn[] TaskColumns(int task) => task switch
    {
        1 =>
        [
            Ui.Column("Поставщик", nameof(Task1Row.SupplierCode), 150),
            Ui.Column("Деталь", nameof(Task1Row.PartName), 140, expand: true),
            Ui.Column("Цена", nameof(Task1Row.Price), 135, "{0:N2}"),
            Ui.Column("Годовой план", nameof(Task1Row.AnnualPlan), 145, "{0:0.###}")
        ],
        2 =>
        [
            Ui.Column("Поставщик", nameof(Task2Row.SupplierCode), 140),
            Ui.Column("Договор", nameof(Task2Row.ContractNumber), 115),
            Ui.Column("Деталь", nameof(Task2Row.PartName), 140, expand: true),
            Ui.Column("План", nameof(Task2Row.PlannedQuantity), 110, "{0:0.###}"),
            Ui.Column("Доля, %", nameof(Task2Row.SharePercent), 105, "{0:N2}"),
            Ui.Column("Минимальная цена", nameof(Task2Row.MinUnitPrice), 145, "{0:N2}")
        ],
        _ => Ui.ContractColumns()
    };
}

internal sealed class TableBrowserWindow : ResultWindows
{
    internal TableBrowserWindow(RecordsService records) => UseTableBrowser(records);
}

internal sealed class SuppliesViewWindow : ResultWindows
{
    internal SuppliesViewWindow(RecordsService records) => UseSuppliesView(records);
}

internal sealed class TaskWindow : ResultWindows
{
    internal TaskWindow(CourseworkQueries queries, int task) => UseTask(queries, task);
}
