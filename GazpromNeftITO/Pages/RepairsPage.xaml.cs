using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using GazpromNeftITO.Data;
using GazpromNeftITO.Logic;
using GazpromNeftITO.Models;
using GazpromNeftITO.Windows;
using MySqlConnector;

namespace GazpromNeftITO.Pages;

public partial class RepairsPage : Page
{
    private readonly IRepairService _repairService;
    private readonly IEquipmentService _equipmentService;
    private readonly IAuthorizationService _authorization;
    private bool _loaded;

    public RepairsPage(IRepairService repairService, IEquipmentService equipmentService,
        IAuthorizationService authorization)
    {
        InitializeComponent();
        _repairService = repairService;
        _equipmentService = equipmentService;
        _authorization = authorization;
    }

    private void Page_Loaded(object sender, RoutedEventArgs e)
    {
        _loaded = true;
        bool canManage = _authorization.CanManageRepairs;

        AddButton.IsEnabled = canManage;
        EditButton.IsEnabled = canManage;
        DeleteButton.IsEnabled = canManage;
        MarkInRepairButton.IsEnabled = canManage;
        MarkRepairedButton.IsEnabled = canManage;
        ReadOnlyBanner.Visibility = canManage ? Visibility.Collapsed : Visibility.Visible;

        LoadRepairs();
    }

    private void LoadRepairs()
    {
        if (!_loaded)
            return;

        try
        {
            List<RepairItem> repairs = _repairService.GetAll(SearchTextBox.Text);

            string period = GetSelectedTag(PeriodComboBox, "all");
            DateTime today = DateTime.Today;

            if (period == "month")
            {
                repairs = repairs
                    .Where(item => item.RepairDate.HasValue
                                   && item.RepairDate.Value.Year == today.Year
                                   && item.RepairDate.Value.Month == today.Month)
                    .ToList();
            }
            else if (period == "year")
            {
                repairs = repairs
                    .Where(item => item.RepairDate.HasValue
                                   && item.RepairDate.Value.Year == today.Year)
                    .ToList();
            }

            repairs = SortRepairs(repairs, GetSelectedTag(SortComboBox, "dateDesc"));

            RepairsGrid.ItemsSource = repairs;
            CountText.Text = $"Найдено: {repairs.Count}";
        }
        catch (Exception exception)
        {
            Messages.ShowDatabaseError(exception);
        }
    }

    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e) => LoadRepairs();

    private void Filter_Changed(object sender, SelectionChangedEventArgs e) => LoadRepairs();

    private void ResetFiltersButton_Click(object sender, RoutedEventArgs e)
    {
        SearchTextBox.Text = string.Empty;
        PeriodComboBox.SelectedIndex = 0;
        SortComboBox.SelectedIndex = 0;
        LoadRepairs();
    }

    private static string GetSelectedTag(ComboBox comboBox, string fallback) =>
        (comboBox.SelectedItem as ComboBoxItem)?.Tag as string ?? fallback;

    private static List<RepairItem> SortRepairs(List<RepairItem> repairs, string key)
    {
        StringComparer comparer = StringComparer.CurrentCultureIgnoreCase;

        return key switch
        {
            "dateAsc" => repairs
                .OrderBy(item => item.RepairDate ?? DateTime.MaxValue)
                .ToList(),
            "costDesc" => repairs
                .OrderByDescending(item => item.RepairCost ?? 0m)
                .ThenByDescending(item => item.RepairDate ?? DateTime.MinValue)
                .ToList(),
            "inventoryAsc" => repairs
                .OrderBy(item => item.InventoryNumber, comparer)
                .ThenByDescending(item => item.RepairDate ?? DateTime.MinValue)
                .ToList(),
            _ => repairs
                .OrderByDescending(item => item.RepairDate ?? DateTime.MinValue)
                .ThenBy(item => item.InventoryNumber, comparer)
                .ToList()
        };
    }

    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_authorization.CanManageRepairs)
            return;

        try
        {
            EntityEditWindow dialog = new(
                "Новый ремонт",
                "Укажите оборудование, описание неисправности, стоимость и дату работ.",
                new[]
                {
                    EditField.Choice("equipmentId", "Оборудование", _repairService.GetEquipmentLookup()),
                    EditField.Multiline("faultDescription", "Описание неисправности", required: true),
                    EditField.Decimal("repairCost", "Стоимость ремонта, ₽", required: false),
                    EditField.Date("repairDate", "Дата ремонта", required: false)
                });

            if (dialog.ShowDialog() != true)
                return;

            RepairEditModel repair = new()
            {
                EquipmentId = GetInt(dialog.Values, "equipmentId"),
                FaultDescription = GetString(dialog.Values, "faultDescription"),
                RepairCost = GetDecimal(dialog.Values, "repairCost"),
                RepairDate = GetDate(dialog.Values, "repairDate")
            };

            if (TryRun(() => _repairService.Add(repair)))
            {
                Messages.ShowInfo("Запись о ремонте добавлена.");
                LoadRepairs();
            }
        }
        catch (Exception exception)
        {
            Messages.ShowDatabaseError(exception);
        }
    }

    private void EditButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_authorization.CanManageRepairs)
            return;

        if (RepairsGrid.SelectedItem is not RepairItem repair)
        {
            Messages.ShowWarning("Сначала выберите запись о ремонте.");
            return;
        }

        try
        {
            Dictionary<string, object?> initial = new()
            {
                ["equipmentId"] = repair.EquipmentId,
                ["faultDescription"] = repair.FaultDescription,
                ["repairCost"] = repair.RepairCost,
                ["repairDate"] = repair.RepairDate
            };

            EntityEditWindow dialog = new(
                $"Ремонт: {repair.InventoryNumber}",
                "Измените данные записи о ремонте.",
                new[]
                {
                    EditField.Choice("equipmentId", "Оборудование", _repairService.GetEquipmentLookup()),
                    EditField.Multiline("faultDescription", "Описание неисправности", required: true),
                    EditField.Decimal("repairCost", "Стоимость ремонта, ₽", required: false),
                    EditField.Date("repairDate", "Дата ремонта", required: false)
                },
                initial);

            if (dialog.ShowDialog() != true)
                return;

            RepairEditModel updated = new()
            {
                EquipmentId = GetInt(dialog.Values, "equipmentId"),
                FaultDescription = GetString(dialog.Values, "faultDescription"),
                RepairCost = GetDecimal(dialog.Values, "repairCost"),
                RepairDate = GetDate(dialog.Values, "repairDate")
            };

            if (TryRun(() => _repairService.Update(repair.Id, updated)))
            {
                Messages.ShowInfo("Запись о ремонте сохранена.");
                LoadRepairs();
            }
        }
        catch (Exception exception)
        {
            Messages.ShowDatabaseError(exception);
        }
    }

    private void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_authorization.CanManageRepairs)
            return;

        if (RepairsGrid.SelectedItem is not RepairItem repair)
        {
            Messages.ShowWarning("Сначала выберите запись о ремонте.");
            return;
        }

        if (!Messages.Confirm($"Удалить запись о ремонте оборудования «{repair.InventoryNumber}» от " +
                              $"{repair.RepairDate:dd.MM.yyyy}?"))
            return;

        if (TryRun(() => _repairService.Delete(repair.Id)))
        {
            Messages.ShowInfo("Запись о ремонте удалена.");
            LoadRepairs();
        }
    }

    private void MarkInRepairButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_authorization.CanManageRepairs)
            return;

        if (RepairsGrid.SelectedItem is not RepairItem repair)
        {
            Messages.ShowWarning("Сначала выберите запись о ремонте.");
            return;
        }

        if (TryRun(() => _repairService.SetEquipmentStatus(repair.EquipmentId, "В ремонте")))
        {
            Messages.ShowInfo("Оборудование переведено в статус «В ремонте».");
            LoadRepairs();
        }
    }

    private void MarkRepairedButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_authorization.CanManageRepairs)
            return;

        if (RepairsGrid.SelectedItem is not RepairItem repair)
        {
            Messages.ShowWarning("Сначала выберите запись о ремонте.");
            return;
        }

        if (TryRun(() => _repairService.SetEquipmentStatus(repair.EquipmentId, "В работе")))
        {
            Messages.ShowInfo("Ремонт завершён. Оборудование переведено в статус «В работе».");
            LoadRepairs();
        }
    }

    private void RepairsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (_authorization.CanManageRepairs && RepairsGrid.SelectedItem is RepairItem)
            EditButton_Click(sender, e);
    }

    private static string GetString(IReadOnlyDictionary<string, object?> values, string key) =>
        values.TryGetValue(key, out object? value) ? Convert.ToString(value) ?? string.Empty : string.Empty;

    private static int GetInt(IReadOnlyDictionary<string, object?> values, string key) =>
        values.TryGetValue(key, out object? value) && value is not null ? Convert.ToInt32(value) : 0;

    private static decimal? GetDecimal(IReadOnlyDictionary<string, object?> values, string key) =>
        values.TryGetValue(key, out object? value) && value is decimal number ? number : null;

    private static DateTime? GetDate(IReadOnlyDictionary<string, object?> values, string key) =>
        values.TryGetValue(key, out object? value) && value is DateTime date ? date : null;

    private static bool TryRun(Action action)
    {
        try
        {
            action();
            return true;
        }
        catch (InvalidOperationException exception)
        {
            Messages.ShowWarning(exception.Message);
        }
        catch (UnauthorizedAccessException exception)
        {
            Messages.ShowWarning(exception.Message);
        }
        catch (MySqlException)
        {
            Messages.ShowWarning(
                "Нельзя выполнить операцию: запись связана с другими данными.\n\n" +
                "Проверьте оборудование и связанные справочники.");
        }
        catch (Exception exception)
        {
            Messages.ShowDatabaseError(exception);
        }

        return false;
    }
}
