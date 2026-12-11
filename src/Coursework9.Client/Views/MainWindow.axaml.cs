using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Coursework9;

public sealed partial class MainWindow : Window
{
    private readonly RecordsService _records = null!;
    private readonly CourseworkQueries _queries = null!;

    private bool _busy;

    public MainWindow()
    {
        InitializeComponent();
    }

    public MainWindow(
        RecordsService records,
        CourseworkQueries queries) : this()
    {
        _records = records;
        _queries = queries;

        ContractsGrid.SelectionChanged += async (_, _) =>
        {
            UpdateActions();

            if (!_busy)
                await RunAsync(ReloadSuppliesAsync);
        };

        PartsGrid.SelectionChanged += (_, _) => UpdateActions();
        SuppliesGrid.SelectionChanged += (_, _) => UpdateActions();

        Opened += async (_, _) => await RunAsync(RefreshAsync);

        UpdateActions();
    }


    private async void OnRefreshClick(
        object? sender, RoutedEventArgs e)
    {
        await RunAsync(RefreshAsync);
    }

    private void OnAllTablesClick(
        object? sender, RoutedEventArgs e)
    {
        new TableBrowserWindow(_records).Show(this);
    }

    private void OnSuppliesViewClick(
        object? sender, RoutedEventArgs e)
    {
        new SuppliesViewWindow(_records).Show(this);
    }

    private void OnTask1Click(
        object? sender, RoutedEventArgs e)
    {
        new TaskWindow(_queries, 1).Show(this);
    }

    private void OnTask2Click(
        object? sender, RoutedEventArgs e)
    {
        new TaskWindow(_queries, 2).Show(this);
    }

    private void OnTask3Click(
        object? sender, RoutedEventArgs e)
    {
        new TaskWindow(_queries, 3).Show(this);
    }



    private async void OnAddContractClick(
        object? sender, RoutedEventArgs e)
    {
        await RunAsync(async () =>
        {
            if (await RecordEditor.ContractAsync(
                this, _records, null))
            {
                await ReloadContractsAsync();
            }
        });
    }

    private async void OnEditContractClick(
        object? sender, RoutedEventArgs e)
    {
        if (ContractsGrid.SelectedItem is not Contract contract)
            return;

        await RunAsync(async () =>
        {
            if (await RecordEditor.ContractAsync(
                this, _records, contract))
            {
                await ReloadContractsAsync();
            }
        });
    }

    private async void OnDeleteContractClick(
        object? sender, RoutedEventArgs e)
    {
        if (ContractsGrid.SelectedItem is not Contract contract)
            return;

        await RunAsync(async () =>
        {
            bool deleted = await RecordEditor.DeleteAsync(
                this,
                "Удаление договора",
                $"Удалить договор № {contract.ContractNumber} и его поставки?",
                () => _records.DeleteContractAsync(
                    contract.ContractNumber)
            );

            if (deleted)
                await ReloadContractsAsync();
        });
    }


    private async void OnAddSupplyClick(
        object? sender, RoutedEventArgs e)
    {
        await EditSupplyAsync(null);
    }

    private async void OnEditSupplyClick(
        object? sender, RoutedEventArgs e)
    {
        if (SuppliesGrid.SelectedItem is PartSupply supply)
            await EditSupplyAsync(supply);
    }

    private async void OnDeleteSupplyClick(
        object? sender, RoutedEventArgs e)
    {
        if (SuppliesGrid.SelectedItem is not PartSupply supply)
            return;

        await RunAsync(async () =>
        {
            bool deleted = await RecordEditor.DeleteAsync(
                this,
                "Удаление поставки",
                $"Удалить поставку детали {supply.PartCode} " +
                $"по договору № {supply.ContractNumber}?",
                () => _records.DeleteSupplyAsync(
                    supply.ContractNumber,
                    supply.PartCode)
            );

            if (deleted)
                await ReloadSuppliesAsync();
        });
    }

    private async void OnSummaryClick(
        object? sender, RoutedEventArgs e)
    {
        if (ContractsGrid.SelectedItem is not Contract contract)
            return;

        await RunAsync(async () =>
        {
            var totals = await _queries.GetSummaryAsync(
                contract.ContractNumber);

            var culture = CultureInfo.GetCultureInfo("ru-RU");

            SummaryText.Text =
                $"Позиций: {totals.SupplyCount} · " +
                $"Стоимость: {totals.TotalCost.ToString("N2", culture)}";
        });
    }

    private async Task EditSupplyAsync(PartSupply? current)
    {
        if (ContractsGrid.SelectedItem is not Contract contract)
            return;

        await RunAsync(async () =>
        {
            var parts = await _records.GetPartsAsync();

            if (parts.Count == 0)
                throw new InvalidOperationException(
                    "Сначала добавь деталь в справочник.");

            bool saved = await RecordEditor.SupplyAsync(
                this, _records, contract, parts, current);

            if (saved)
                await ReloadSuppliesAsync();
        });
    }

    private async void OnAddPartClick(
        object? sender, RoutedEventArgs e)
    {
        await RunAsync(async () =>
        {
            if (await RecordEditor.PartAsync(
                this, _records, null))
            {
                await RefreshAsync();
            }
        });
    }

    private async void OnEditPartClick(
        object? sender, RoutedEventArgs e)
    {
        if (PartsGrid.SelectedItem is not Part part)
            return;

        await RunAsync(async () =>
        {
            if (await RecordEditor.PartAsync(
                this, _records, part))
            {
                await RefreshAsync();
            }
        });
    }

    private async void OnDeletePartClick(
        object? sender, RoutedEventArgs e)
    {
        if (PartsGrid.SelectedItem is not Part part)
            return;

        await RunAsync(async () =>
        {
            bool deleted = await RecordEditor.DeleteAsync(
                this,
                "Удаление детали",
                $"Удалить деталь «{part.PartName}» и её поставки?",
                () => _records.DeletePartAsync(part.PartCode)
            );

            if (deleted)
                await RefreshAsync();
        });
    }


    private async Task RefreshAsync()
    {
        var selectedCode =
            (PartsGrid.SelectedItem as Part)?.PartCode;

        var parts = await _records.GetPartsAsync();

        PartsGrid.ItemsSource = parts;

        PartsGrid.SelectedItem =
            parts.Find(p => p.PartCode == selectedCode)
            ?? parts.FirstOrDefault();

        await ReloadContractsAsync();
    }

    private async Task ReloadContractsAsync()
    {
        var selectedNumber =
            (ContractsGrid.SelectedItem as Contract)?.ContractNumber;

        var contracts = await _records.GetContractsAsync();

        ContractsGrid.ItemsSource = contracts;

        ContractsGrid.SelectedItem =
            contracts.Find(c => c.ContractNumber == selectedNumber)
            ?? contracts.FirstOrDefault();

        await ReloadSuppliesAsync();
    }

    private async Task ReloadSuppliesAsync()
    {
        var contract = ContractsGrid.SelectedItem as Contract;
        var selected = SuppliesGrid.SelectedItem as PartSupply;

        SummaryText.Text = "";

        SuppliesTitle.Text = contract is null
            ? "Поставки договора"
            : $"Поставки договора № {contract.ContractNumber}";

        SuppliesGrid.ItemsSource = null;

        if (contract is null)
        {
            SummaryText.Text = "Выбери договор.";
            return;
        }

        var supplies = await _records.GetSuppliesAsync(
            contract.ContractNumber);

        SuppliesGrid.ItemsSource = supplies;

        SuppliesGrid.SelectedItem =
            selected?.ContractNumber == contract.ContractNumber
                ? supplies.Find(s => s.PartCode == selected.PartCode)
                : null;

        if (supplies.Count == 0)
            SummaryText.Text = "У договора пока нет поставок.";
    }


    private void UpdateActions()
    {
        bool hasContract =
            ContractsGrid.SelectedItem is Contract;

        bool hasSupply =
            SuppliesGrid.SelectedItem is PartSupply;

        bool hasPart =
            PartsGrid.SelectedItem is Part;

        EditContractButton.IsEnabled = hasContract;
        DeleteContractButton.IsEnabled = hasContract;

        AddSupplyButton.IsEnabled = hasContract;
        SummaryButton.IsEnabled = hasContract;

        EditSupplyButton.IsEnabled = hasSupply;
        DeleteSupplyButton.IsEnabled = hasSupply;

        EditPartButton.IsEnabled = hasPart;
        DeletePartButton.IsEnabled = hasPart;
    }

    private async Task RunAsync(Func<Task> action)
    {
        if (_busy)
            return;

        _busy = true;
        MainTabs.IsEnabled = false;
        StatusText.Text = "Загрузка...";

        try
        {
            await action();
            StatusText.Text = "";
        }
        catch (Exception exception)
        {
            StatusText.Text = exception.GetBaseException().Message;
        }
        finally
        {
            _busy = false;
            MainTabs.IsEnabled = true;
            UpdateActions();
        }
    }
}
