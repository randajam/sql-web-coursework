using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Coursework9;

public sealed partial class RecordEditor : Window
{
    private Func<Task>? _submit;
    private bool _saving;

    public RecordEditor()
    {
        InitializeComponent();

        var numberFormat = CultureInfo.GetCultureInfo("ru-RU").NumberFormat;
        PartPriceInput.NumberFormat = numberFormat;
        SupplyQuantityInput.NumberFormat = numberFormat;
        SupplyPriceInput.NumberFormat = numberFormat;
        SignedOnInput.SelectedDate = DateValue(DateOnly.FromDateTime(DateTime.Today));

        Closing += (_, args) =>
        {
            if (_saving)
                args.Cancel = true;
        };
    }

    internal static Task<bool> ContractAsync(Window owner, RecordsService records, Contract? current)
    {
        var editor = new RecordEditor();
        editor.SelectPanel(editor.ContractFields,
            current is null ? "Новый договор" : $"Договор № {current.ContractNumber}");
        editor.SupplierInput.Text = current?.SupplierCode;
        if (current is not null)
            editor.SignedOnInput.SelectedDate = DateValue(current.SignedOn);

        editor._submit = () => records.SaveContractAsync(new Contract
        {
            ContractNumber = current?.ContractNumber ?? 0,
            SupplierCode = RequiredText(editor.SupplierInput, "Укажи код поставщика."),
            SignedOn = RequiredDate(editor.SignedOnInput, "Укажи дату заключения.")
        }, current is null);

        return editor.ShowDialog<bool>(owner);
    }

    internal static Task<bool> PartAsync(Window owner, RecordsService records, Part? current)
    {
        var editor = new RecordEditor();
        editor.SelectPanel(editor.PartFields,
            current is null ? "Новая деталь" : "Редактирование детали");
        editor.PartCodeInput.Text = current?.PartCode;
        editor.PartCodeInput.IsReadOnly = current is not null;
        editor.PartNameInput.Text = current?.PartName;
        editor.PartUnitInput.Text = current?.UnitOfMeasure ?? "шт.";
        editor.PartPriceInput.Value = current?.PlannedUnitPrice ?? 0;
        if (current is not null)
        {
            editor.PartTypeInput.SelectedItem = editor.PartTypeInput.Items
                .OfType<ComboBoxItem>()
                .FirstOrDefault(item => item.Content is string type && type == current.PartType);
        }

        editor._submit = () => records.SavePartAsync(new Part
        {
            PartCode = RequiredText(editor.PartCodeInput, "Укажи код детали."),
            PartName = RequiredText(editor.PartNameInput, "Укажи наименование детали."),
            PartType = editor.PartTypeInput.SelectedItem is ComboBoxItem { Content: string type }
                ? type
                : throw new InvalidOperationException("Выбери тип детали."),
            UnitOfMeasure = RequiredText(editor.PartUnitInput, "Укажи единицу измерения."),
            PlannedUnitPrice = RequiredNumber(editor.PartPriceInput, "Укажи плановую цену.")
        }, current is null);

        return editor.ShowDialog<bool>(owner);
    }

    internal static Task<bool> SupplyAsync(Window owner, RecordsService records, Contract contract,
        IReadOnlyList<Part> parts, PartSupply? current)
    {
        var editor = new RecordEditor();
        editor.SelectPanel(editor.SupplyFields,
            current is null ? "Новая поставка" : "Редактирование поставки");
        var choices = parts.Select(part => new PartChoice(part, $"{part.PartCode} · {part.PartName}")).ToArray();
        editor.SupplyPartInput.ItemsSource = choices;
        editor.SupplyPartInput.IsEnabled = current is null;
        editor.SupplyPartInput.SelectedItem = current is null
            ? choices.FirstOrDefault()
            : choices.FirstOrDefault(choice => choice.Part.PartCode == current.PartCode);
        editor.SupplyStartInput.SelectedDate = DateValue(current?.SupplyStartOn ?? contract.SignedOn);
        editor.SupplyEndInput.SelectedDate = DateValue(current?.SupplyEndOn ?? contract.SignedOn);
        editor.SupplyUnitInput.Text = current?.UnitOfMeasure;
        editor.SupplyQuantityInput.Value = current?.PlannedQuantity ?? 1;
        editor.SupplyPriceInput.Value = current?.UnitPrice ?? 0;
        editor._submit = () => editor.SaveSupplyAsync(records, contract.ContractNumber, current is null);

        return editor.ShowDialog<bool>(owner);
    }

    internal static Task<bool> DeleteAsync(Window owner, string title, string message, Func<Task> delete)
    {
        var editor = new RecordEditor();
        editor.SelectPanel(editor.DeleteMessage, title);
        editor.DeleteMessage.Text = message;
        editor._submit = delete;

        return editor.ShowDialog<bool>(owner);
    }

    private void SelectPanel(Control panel, string title)
    {
        Title = title;
        HeadingText.Text = title;
        ContractFields.IsVisible = panel == ContractFields;
        PartFields.IsVisible = panel == PartFields;
        SupplyFields.IsVisible = panel == SupplyFields;
        DeleteMessage.IsVisible = panel == DeleteMessage;
        DeleteButton.IsVisible = DeleteMessage.IsVisible;
        SaveButton.IsVisible = !DeleteButton.IsVisible;
        SaveButton.IsDefault = SaveButton.IsVisible;
    }

    private Task SaveSupplyAsync(RecordsService records, long contractNumber, bool isNew)
    {
        if (SupplyPartInput.SelectedItem is not PartChoice choice)
            throw new InvalidOperationException("Выбери деталь из справочника.");

        var startOn = RequiredDate(SupplyStartInput, "Укажи дату начала поставки.");
        var endOn = RequiredDate(SupplyEndInput, "Укажи дату окончания поставки.");
        if (endOn < startOn)
            throw new InvalidOperationException("Дата окончания должна быть не раньше даты начала.");

        return records.SaveSupplyAsync(new PartSupply
        {
            ContractNumber = contractNumber,
            PartCode = choice.Part.PartCode,
            UnitOfMeasure = isNew
                ? SupplyUnitInput.Text?.Trim() ?? ""
                : RequiredText(SupplyUnitInput, "Укажи единицу измерения."),
            SupplyStartOn = startOn,
            SupplyEndOn = endOn,
            PlannedQuantity = RequiredNumber(SupplyQuantityInput, "Укажи плановое количество."),
            UnitPrice = RequiredNumber(SupplyPriceInput, "Укажи договорную цену.")
        }, isNew);
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e)
    {
        if (!_saving)
            Close(false);
    }

    private async void OnSubmitClick(object? sender, RoutedEventArgs e)
    {
        if (_saving || _submit is null)
            return;

        SetSaving(true);
        ErrorText.IsVisible = false;
        try
        {
            await _submit();
        }
        catch (Exception exception)
        {
            ErrorText.Text = exception.GetBaseException().Message;
            ErrorText.IsVisible = true;
            return;
        }
        finally
        {
            SetSaving(false);
        }

        Close(true);
    }

    private void SetSaving(bool saving)
    {
        _saving = saving;
        CancelButton.IsEnabled = !saving;
        SaveButton.IsEnabled = !saving;
        DeleteButton.IsEnabled = !saving;
        FieldsPanel.IsEnabled = !saving;
    }

    private static DateTimeOffset DateValue(DateOnly date) =>
        new(date.ToDateTime(TimeOnly.MinValue));

    private static DateOnly RequiredDate(DatePicker input, string message) => input.SelectedDate is { } date
        ? DateOnly.FromDateTime(date.DateTime)
        : throw new InvalidOperationException(message);

    private static decimal RequiredNumber(NumericUpDown input, string message) =>
        input.Value ?? throw new InvalidOperationException(message);

    private static string RequiredText(TextBox input, string message) => !string.IsNullOrWhiteSpace(input.Text)
        ? input.Text.Trim()
        : throw new InvalidOperationException(message);

    private sealed record PartChoice(Part Part, string Label)
    {
        public override string ToString() => Label;
    }
}
