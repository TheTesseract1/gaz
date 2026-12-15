using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using GazpromNeftITO.Data;
using GazpromNeftITO.Logic;
using GazpromNeftITO.Models;
using GazpromNeftITO.Windows;
using MySqlConnector;

namespace GazpromNeftITO.Pages;

public partial class EquipmentPage : Page
{
    private readonly IEquipmentService _equipmentService;
    private readonly IEquipmentDictionaryService _dictionaryService;
    private readonly IAuthorizationService _authorization;
    private bool _loaded;

    public EquipmentPage(IEquipmentService equipmentService,
        IEquipmentDictionaryService dictionaryService,
        IAuthorizationService authorization)
    {
        InitializeComponent();
        _equipmentService = equipmentService;
        _dictionaryService = dictionaryService;
        _authorization = authorization;
    }

    public bool CanManageEquipment => _authorization.CanManageEquipment;

    private void Page_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            List<LookupItem> statuses = new() { new LookupItem { Id = 0, Name = "Все статусы" } };
            statuses.AddRange(_equipmentService.GetStatuses());

            List<LookupItem> categories = new() { new LookupItem { Id = 0, Name = "Все категории" } };
            categories.AddRange(_equipmentService.GetCategories());

            StatusFilterComboBox.ItemsSource = statuses;
            CategoryFilterComboBox.ItemsSource = categories;
            StatusFilterComboBox.SelectedValue = 0;
            CategoryFilterComboBox.SelectedValue = 0;

            _loaded = true;
            ReadOnlyBanner.Visibility = CanManageEquipment ? Visibility.Collapsed : Visibility.Visible;

            LoadEquipment();
            LoadAuxForSelectedTab();
        }
        catch (Exception exception)
        {
            Messages.ShowDatabaseError(exception);
        }
    }

    private void LoadEquipment()
    {
        if (!_loaded)
            return;

        try
        {
            int? statusId = StatusFilterComboBox.SelectedValue is int status && status > 0 ? status : null;
            int? categoryId = CategoryFilterComboBox.SelectedValue is int category && category > 0 ? category : null;

            List<EquipmentItem> equipment = _equipmentService.GetAll(
                SearchTextBox.Text, statusId, categoryId);

            string sortKey = (SortComboBox.SelectedItem as ComboBoxItem)?.Tag as string
                             ?? "inventoryAsc";

            EquipmentGrid.ItemsSource = SortEquipment(equipment, sortKey);
            EquipmentCountText.Text = $"Показано единиц оборудования: {equipment.Count}";
        }
        catch (Exception exception)
        {
            Messages.ShowDatabaseError(exception);
        }
    }

    private void Filter_Changed(object sender, EventArgs e) => LoadEquipment();

    private void ResetFiltersButton_Click(object sender, RoutedEventArgs e)
    {
        SearchTextBox.Text = string.Empty;
        StatusFilterComboBox.SelectedValue = 0;
        CategoryFilterComboBox.SelectedValue = 0;
        SortComboBox.SelectedIndex = 0;
        LoadEquipment();
    }

    private static List<EquipmentItem> SortEquipment(List<EquipmentItem> equipment, string key)
    {
        StringComparer comparer = StringComparer.CurrentCultureIgnoreCase;

        return key switch
        {
            "inventoryDesc" => equipment
                .OrderByDescending(item => item.InventoryNumber, comparer)
                .ToList(),
            "model" => equipment
                .OrderBy(item => item.ModelName, comparer)
                .ToList(),
            "manufacturer" => equipment
                .OrderBy(item => item.ManufacturerName, comparer)
                .ThenBy(item => item.ModelName, comparer)
                .ToList(),
            "status" => equipment
                .OrderBy(item => item.StatusName, comparer)
                .ThenBy(item => item.InventoryNumber, comparer)
                .ToList(),
            "category" => equipment
                .OrderBy(item => item.CategoryName, comparer)
                .ThenBy(item => item.ModelName, comparer)
                .ToList(),
            _ => equipment
                .OrderBy(item => item.InventoryNumber, comparer)
                .ToList()
        };
    }

    private void AddEquipmentButton_Click(object sender, RoutedEventArgs e)
    {
        if (!CanManageEquipment)
            return;

        try
        {
            EntityEditWindow dialog = new(
                "Новое оборудование",
                "Заполните учётные данные. Модель, статус и договор выбираются из справочников.",
                new[]
                {
                    EditField.Text("inventoryNumber", "Инвентарный номер"),
                    EditField.Text("serialNumber", "Серийный номер"),
                    EditField.Choice("modelId", "Модель", _equipmentService.GetModels()),
                    EditField.Choice("statusId", "Статус", _equipmentService.GetStatuses()),
                    EditField.Choice("contractId", "Договор поставки", _equipmentService.GetContracts())
                });

            if (dialog.ShowDialog() != true)
                return;

            EquipmentEditModel equipment = new()
            {
                InventoryNumber = GetString(dialog.Values, "inventoryNumber"),
                SerialNumber = GetString(dialog.Values, "serialNumber"),
                ModelId = GetInt(dialog.Values, "modelId"),
                StatusId = GetInt(dialog.Values, "statusId"),
                ContractId = GetInt(dialog.Values, "contractId")
            };

            if (TryRun(() => _equipmentService.AddEquipment(equipment)))
            {
                Messages.ShowInfo("Оборудование добавлено в реестр.");
                LoadEquipment();
            }
        }
        catch (Exception exception)
        {
            Messages.ShowDatabaseError(exception);
        }
    }

    private void EditEquipmentButton_Click(object sender, RoutedEventArgs e)
    {
        if (!CanManageEquipment)
            return;

        if (EquipmentGrid.SelectedItem is not EquipmentItem equipment)
        {
            Messages.ShowWarning("Сначала выберите оборудование в списке.");
            return;
        }

        try
        {
            Dictionary<string, object?> initial = new()
            {
                ["inventoryNumber"] = equipment.InventoryNumber,
                ["serialNumber"] = equipment.SerialNumber,
                ["modelId"] = equipment.ModelId,
                ["statusId"] = equipment.StatusId,
                ["contractId"] = equipment.ContractId
            };

            EntityEditWindow dialog = new(
                $"Оборудование: {equipment.InventoryNumber}",
                "Измените учётные данные оборудования.",
                new[]
                {
                    EditField.Text("inventoryNumber", "Инвентарный номер"),
                    EditField.Text("serialNumber", "Серийный номер"),
                    EditField.Choice("modelId", "Модель", _equipmentService.GetModels()),
                    EditField.Choice("statusId", "Статус", _equipmentService.GetStatuses()),
                    EditField.Choice("contractId", "Договор поставки", _equipmentService.GetContracts())
                },
                initial);

            if (dialog.ShowDialog() != true)
                return;

            EquipmentEditModel updated = new()
            {
                InventoryNumber = GetString(dialog.Values, "inventoryNumber"),
                SerialNumber = GetString(dialog.Values, "serialNumber"),
                ModelId = GetInt(dialog.Values, "modelId"),
                StatusId = GetInt(dialog.Values, "statusId"),
                ContractId = GetInt(dialog.Values, "contractId")
            };

            if (TryRun(() => _equipmentService.UpdateEquipment(equipment.Id, updated)))
            {
                Messages.ShowInfo("Данные оборудования сохранены.");
                LoadEquipment();
            }
        }
        catch (Exception exception)
        {
            Messages.ShowDatabaseError(exception);
        }
    }

    private void DeleteEquipmentButton_Click(object sender, RoutedEventArgs e)
    {
        if (!CanManageEquipment)
            return;

        if (EquipmentGrid.SelectedItem is not EquipmentItem equipment)
        {
            Messages.ShowWarning("Сначала выберите оборудование в списке.");
            return;
        }

        if (!Messages.Confirm($"Удалить оборудование «{equipment.InventoryNumber} — {equipment.DisplayName}»?\n\n" +
                              "Удаление невозможно, если на оборудование ссылаются ремонты, ПО или перемещения."))
            return;

        if (TryRun(() => _equipmentService.DeleteEquipment(equipment.Id)))
        {
            Messages.ShowInfo("Оборудование удалено.");
            LoadEquipment();
        }
    }

    private void EquipmentGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (CanManageEquipment && EquipmentGrid.SelectedItem is EquipmentItem)
            EditEquipmentButton_Click(sender, e);
    }

    private void Tabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loaded)
            LoadAuxForSelectedTab();
    }

    private void LoadAuxForSelectedTab()
    {
        switch (Tabs.SelectedIndex)
        {
            case 1:
                LoadModels();
                break;
            case 2:
                LoadStatuses();
                break;
            case 3:
                LoadContracts();
                break;
            case 4:
                LoadSuppliers();
                break;
            case 5:
                LoadSoftware();
                break;
            case 6:
                LoadInstalled();
                break;
            case 7:
                LoadMovements();
                break;
        }
    }

    private void LoadModels()
    {
        DataTable table = _dictionaryService.GetModelsTable();
        ModelsGrid.ItemsSource = table.DefaultView;
        ModelsCountText.Text = $"Моделей: {table.Rows.Count}";
    }

    private void LoadStatuses()
    {
        DataTable table = _dictionaryService.GetStatusesTable();
        StatusesGrid.ItemsSource = table.DefaultView;
        StatusesCountText.Text = $"Статусов: {table.Rows.Count}";
    }

    private void LoadContracts()
    {
        DataTable table = _dictionaryService.GetContractsTable();
        ContractsGrid.ItemsSource = table.DefaultView;
        ContractsCountText.Text = $"Договоров: {table.Rows.Count}";
    }

    private void LoadSuppliers()
    {
        DataTable table = _dictionaryService.GetSuppliersTable();
        SuppliersGrid.ItemsSource = table.DefaultView;
        SuppliersCountText.Text = $"Поставщиков: {table.Rows.Count}";
    }

    private void LoadSoftware()
    {
        DataTable table = _dictionaryService.GetSoftwareTable();
        SoftwareGrid.ItemsSource = table.DefaultView;
        SoftwareCountText.Text = $"Программ: {table.Rows.Count}";
    }

    private void LoadInstalled()
    {
        DataTable table = _dictionaryService.GetInstalledSoftwareTable();
        InstalledGrid.ItemsSource = table.DefaultView;
        InstalledCountText.Text = $"Записей об установке: {table.Rows.Count}";
    }

    private void LoadMovements()
    {
        DataTable table = _dictionaryService.GetMovementsTable();
        MovementsGrid.ItemsSource = table.DefaultView;
        MovementsCountText.Text = $"Перемещений: {table.Rows.Count}";
    }

    private void ReloadAux(string tag)
    {
        switch (tag)
        {
            case "Models":
                LoadModels();
                break;
            case "Statuses":
                LoadStatuses();
                break;
            case "Contracts":
                LoadContracts();
                break;
            case "Suppliers":
                LoadSuppliers();
                break;
            case "Software":
                LoadSoftware();
                break;
            case "Installed":
                LoadInstalled();
                break;
            case "Movements":
                LoadMovements();
                break;
        }
    }

    private void AuxAddButton_Click(object sender, RoutedEventArgs e)
    {
        if (!CanManageEquipment)
            return;

        string tag = (sender as Button)?.Tag as string ?? string.Empty;

        switch (tag)
        {
            case "Models":
            {
                EntityEditWindow dialog = new(
                    "Новая модель",
                    "Модель связывает производителя, категорию и технические характеристики.",
                    new[]
                    {
                        EditField.Text("name", "Название модели"),
                        EditField.Choice("manufacturerId", "Производитель", _equipmentService.GetManufacturers()),
                        EditField.Choice("categoryId", "Категория", _equipmentService.GetCategories()),
                        EditField.Multiline("specifications", "Характеристики", required: false)
                    });

                if (dialog.ShowDialog() != true)
                    return;

                if (TryRun(() => _dictionaryService.AddModel(
                        GetString(dialog.Values, "name"),
                        GetInt(dialog.Values, "manufacturerId"),
                        GetInt(dialog.Values, "categoryId"),
                        GetStringOrNull(dialog.Values, "specifications"))))
                {
                    Messages.ShowInfo("Модель добавлена.");
                    LoadModels();
                }
                break;
            }
            case "Statuses":
            {
                EntityEditWindow dialog = new(
                    "Новый статус",
                    "Например: «В работе», «На складе», «В ремонте», «Списано».",
                    new[] { EditField.Text("name", "Название статуса") });

                if (dialog.ShowDialog() != true)
                    return;

                if (TryRun(() => _dictionaryService.AddStatus(GetString(dialog.Values, "name"))))
                {
                    Messages.ShowInfo("Статус добавлен.");
                    LoadStatuses();
                }
                break;
            }
            case "Contracts":
            {
                EntityEditWindow dialog = new(
                    "Новый договор",
                    "Укажите номер, дату и поставщика.",
                    new[]
                    {
                        EditField.Text("number", "Номер договора"),
                        EditField.Date("date", "Дата договора", required: false),
                        EditField.Choice("supplierId", "Поставщик", _equipmentService.GetSuppliers())
                    });

                if (dialog.ShowDialog() != true)
                    return;

                if (TryRun(() => _dictionaryService.AddContract(
                        GetString(dialog.Values, "number"),
                        GetDate(dialog.Values, "date"),
                        GetInt(dialog.Values, "supplierId"))))
                {
                    Messages.ShowInfo("Договор добавлен.");
                    LoadContracts();
                }
                break;
            }
            case "Suppliers":
            {
                EntityEditWindow dialog = new(
                    "Новый поставщик",
                    "Контактные данные необязательны, кроме названия.",
                    new[]
                    {
                        EditField.Text("name", "Название поставщика"),
                        EditField.Text("contactPerson", "Контактное лицо", required: false),
                        EditField.Text("phone", "Телефон", required: false),
                        EditField.Text("email", "Электронная почта", required: false),
                        EditField.Text("inn", "ИНН", required: false)
                    });

                if (dialog.ShowDialog() != true)
                    return;

                if (TryRun(() => _dictionaryService.AddSupplier(
                        GetString(dialog.Values, "name"),
                        GetStringOrNull(dialog.Values, "contactPerson"),
                        GetStringOrNull(dialog.Values, "phone"),
                        GetStringOrNull(dialog.Values, "email"),
                        GetStringOrNull(dialog.Values, "inn"))))
                {
                    Messages.ShowInfo("Поставщик добавлен.");
                    LoadSuppliers();
                }
                break;
            }
            case "Software":
            {
                EntityEditWindow dialog = new(
                    "Новая программа",
                    "Лицензионный ключ и срок действия можно не указывать.",
                    new[]
                    {
                        EditField.Text("name", "Название программы"),
                        EditField.Text("licenseKey", "Лицензионный ключ", required: false),
                        EditField.Date("expirationDate", "Действует до", required: false)
                    });

                if (dialog.ShowDialog() != true)
                    return;

                if (TryRun(() => _dictionaryService.AddSoftware(
                        GetString(dialog.Values, "name"),
                        GetStringOrNull(dialog.Values, "licenseKey"),
                        GetDate(dialog.Values, "expirationDate"))))
                {
                    Messages.ShowInfo("Программа добавлена.");
                    LoadSoftware();
                }
                break;
            }
            case "Installed":
            {
                EntityEditWindow dialog = new(
                    "Установка программного обеспечения",
                    "Выберите оборудование, программу и дату установки.",
                    new[]
                    {
                        EditField.Choice("equipmentId", "Оборудование", _equipmentService.GetEquipmentLookup()),
                        EditField.Choice("softwareId", "Программа", _equipmentService.GetSoftware()),
                        EditField.Date("installDate", "Дата установки", required: false)
                    });

                if (dialog.ShowDialog() != true)
                    return;

                if (TryRun(() => _dictionaryService.AddInstalledSoftware(
                        GetInt(dialog.Values, "equipmentId"),
                        GetInt(dialog.Values, "softwareId"),
                        GetDate(dialog.Values, "installDate"))))
                {
                    Messages.ShowInfo("Запись об установке добавлена.");
                    LoadInstalled();
                }
                break;
            }
            case "Movements":
            {
                EntityEditWindow dialog = new(
                    "Новое перемещение",
                    "Выдача оборудования сотруднику в кабинет. Дату возврата можно заполнить позже.",
                    new[]
                    {
                        EditField.Choice("equipmentId", "Оборудование", _equipmentService.GetEquipmentLookup()),
                        EditField.Choice("employeeId", "Сотрудник", _equipmentService.GetEmployees()),
                        EditField.Choice("locationId", "Кабинет", _equipmentService.GetLocations()),
                        EditField.Date("moveDate", "Дата выдачи", required: true),
                        EditField.Date("returnDate", "Дата возврата", required: false)
                    });

                if (dialog.ShowDialog() != true)
                    return;

                if (TryRun(() => _dictionaryService.AddMovement(
                        GetInt(dialog.Values, "equipmentId"),
                        GetInt(dialog.Values, "employeeId"),
                        GetInt(dialog.Values, "locationId"),
                        GetDate(dialog.Values, "moveDate"),
                        GetDate(dialog.Values, "returnDate"))))
                {
                    Messages.ShowInfo("Перемещение добавлено.");
                    LoadMovements();
                    LoadEquipment();
                }
                break;
            }
        }
    }

    private void AuxEditButton_Click(object sender, RoutedEventArgs e)
    {
        if (!CanManageEquipment)
            return;

        string tag = (sender as Button)?.Tag as string ?? string.Empty;
        DataGrid? grid = GetAuxGrid(tag);
        if (grid?.SelectedItem is not DataRowView row)
        {
            Messages.ShowWarning("Сначала выберите строку в таблице.");
            return;
        }

        switch (tag)
        {
            case "Models":
            {
                Dictionary<string, object?> initial = new()
                {
                    ["name"] = RowString(row, "Модель"),
                    ["manufacturerId"] = RowInt(row, "_manufacturerId"),
                    ["categoryId"] = RowInt(row, "_categoryId"),
                    ["specifications"] = RowString(row, "Характеристики")
                };

                EntityEditWindow dialog = new(
                    "Изменение модели",
                    "Измените данные модели оборудования.",
                    new[]
                    {
                        EditField.Text("name", "Название модели"),
                        EditField.Choice("manufacturerId", "Производитель", _equipmentService.GetManufacturers()),
                        EditField.Choice("categoryId", "Категория", _equipmentService.GetCategories()),
                        EditField.Multiline("specifications", "Характеристики", required: false)
                    },
                    initial);

                if (dialog.ShowDialog() != true)
                    return;

                if (TryRun(() => _dictionaryService.UpdateModel(
                        RowInt(row, "_id"),
                        GetString(dialog.Values, "name"),
                        GetInt(dialog.Values, "manufacturerId"),
                        GetInt(dialog.Values, "categoryId"),
                        GetStringOrNull(dialog.Values, "specifications"))))
                {
                    Messages.ShowInfo("Модель сохранена.");
                    LoadModels();
                }
                break;
            }
            case "Statuses":
            {
                EntityEditWindow dialog = new(
                    "Изменение статуса",
                    "Название статуса отображается в карточке оборудования.",
                    new[] { EditField.Text("name", "Название статуса") },
                    new Dictionary<string, object?> { ["name"] = RowString(row, "Статус") });

                if (dialog.ShowDialog() != true)
                    return;

                if (TryRun(() => _dictionaryService.UpdateStatus(
                        RowInt(row, "_id"), GetString(dialog.Values, "name"))))
                {
                    Messages.ShowInfo("Статус сохранён.");
                    LoadStatuses();
                }
                break;
            }
            case "Contracts":
            {
                Dictionary<string, object?> initial = new()
                {
                    ["number"] = RowString(row, "Договор"),
                    ["date"] = RowDate(row, "Дата"),
                    ["supplierId"] = RowInt(row, "_supplierId")
                };

                EntityEditWindow dialog = new(
                    "Изменение договора",
                    "Измените номер, дату или поставщика.",
                    new[]
                    {
                        EditField.Text("number", "Номер договора"),
                        EditField.Date("date", "Дата договора", required: false),
                        EditField.Choice("supplierId", "Поставщик", _equipmentService.GetSuppliers())
                    },
                    initial);

                if (dialog.ShowDialog() != true)
                    return;

                if (TryRun(() => _dictionaryService.UpdateContract(
                        RowInt(row, "_id"),
                        GetString(dialog.Values, "number"),
                        GetDate(dialog.Values, "date"),
                        GetInt(dialog.Values, "supplierId"))))
                {
                    Messages.ShowInfo("Договор сохранён.");
                    LoadContracts();
                }
                break;
            }
            case "Suppliers":
            {
                Dictionary<string, object?> initial = new()
                {
                    ["name"] = RowString(row, "Поставщик"),
                    ["contactPerson"] = RowString(row, "Контактное лицо"),
                    ["phone"] = RowString(row, "Телефон"),
                    ["email"] = RowString(row, "Почта"),
                    ["inn"] = RowString(row, "ИНН")
                };

                EntityEditWindow dialog = new(
                    "Изменение поставщика",
                    "Измените контактные данные поставщика.",
                    new[]
                    {
                        EditField.Text("name", "Название поставщика"),
                        EditField.Text("contactPerson", "Контактное лицо", required: false),
                        EditField.Text("phone", "Телефон", required: false),
                        EditField.Text("email", "Электронная почта", required: false),
                        EditField.Text("inn", "ИНН", required: false)
                    },
                    initial);

                if (dialog.ShowDialog() != true)
                    return;

                if (TryRun(() => _dictionaryService.UpdateSupplier(
                        RowInt(row, "_id"),
                        GetString(dialog.Values, "name"),
                        GetStringOrNull(dialog.Values, "contactPerson"),
                        GetStringOrNull(dialog.Values, "phone"),
                        GetStringOrNull(dialog.Values, "email"),
                        GetStringOrNull(dialog.Values, "inn"))))
                {
                    Messages.ShowInfo("Поставщик сохранён.");
                    LoadSuppliers();
                }
                break;
            }
            case "Software":
            {
                Dictionary<string, object?> initial = new()
                {
                    ["name"] = RowString(row, "Программа"),
                    ["licenseKey"] = RowString(row, "Лицензионный ключ"),
                    ["expirationDate"] = RowDate(row, "Действует до")
                };

                EntityEditWindow dialog = new(
                    "Изменение программы",
                    "Измените название, ключ или срок действия лицензии.",
                    new[]
                    {
                        EditField.Text("name", "Название программы"),
                        EditField.Text("licenseKey", "Лицензионный ключ", required: false),
                        EditField.Date("expirationDate", "Действует до", required: false)
                    },
                    initial);

                if (dialog.ShowDialog() != true)
                    return;

                if (TryRun(() => _dictionaryService.UpdateSoftware(
                        RowInt(row, "_id"),
                        GetString(dialog.Values, "name"),
                        GetStringOrNull(dialog.Values, "licenseKey"),
                        GetDate(dialog.Values, "expirationDate"))))
                {
                    Messages.ShowInfo("Программа сохранена.");
                    LoadSoftware();
                }
                break;
            }
            case "Movements":
            {
                Dictionary<string, object?> initial = new()
                {
                    ["equipmentId"] = RowInt(row, "_equipmentId"),
                    ["employeeId"] = RowInt(row, "_employeeId"),
                    ["locationId"] = RowInt(row, "_locationId"),
                    ["moveDate"] = RowDate(row, "Дата выдачи"),
                    ["returnDate"] = RowDate(row, "Дата возврата")
                };

                EntityEditWindow dialog = new(
                    "Изменение перемещения",
                    "Измените оборудование, сотрудника, кабинет или даты.",
                    new[]
                    {
                        EditField.Choice("equipmentId", "Оборудование", _equipmentService.GetEquipmentLookup()),
                        EditField.Choice("employeeId", "Сотрудник", _equipmentService.GetEmployees()),
                        EditField.Choice("locationId", "Кабинет", _equipmentService.GetLocations()),
                        EditField.Date("moveDate", "Дата выдачи", required: true),
                        EditField.Date("returnDate", "Дата возврата", required: false)
                    },
                    initial);

                if (dialog.ShowDialog() != true)
                    return;

                if (TryRun(() => _dictionaryService.UpdateMovement(
                        RowInt(row, "_id"),
                        GetInt(dialog.Values, "equipmentId"),
                        GetInt(dialog.Values, "employeeId"),
                        GetInt(dialog.Values, "locationId"),
                        GetDate(dialog.Values, "moveDate"),
                        GetDate(dialog.Values, "returnDate"))))
                {
                    Messages.ShowInfo("Перемещение сохранено.");
                    LoadMovements();
                    LoadEquipment();
                }
                break;
            }
            case "Installed":
                Messages.ShowInfo("Для изменения записи удалите её и добавьте новую.");
                break;
        }
    }

    private void AuxDeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (!CanManageEquipment)
            return;

        string tag = (sender as Button)?.Tag as string ?? string.Empty;
        DataGrid? grid = GetAuxGrid(tag);
        if (grid?.SelectedItem is not DataRowView row)
        {
            Messages.ShowWarning("Сначала выберите строку в таблице.");
            return;
        }

        int id = RowInt(row, "_id");
        string text = tag switch
        {
            "Models" => $"Удалить модель «{RowString(row, "Модель")}»?",
            "Statuses" => $"Удалить статус «{RowString(row, "Статус")}»?",
            "Contracts" => $"Удалить договор «{RowString(row, "Договор")}»?",
            "Suppliers" => $"Удалить поставщика «{RowString(row, "Поставщик")}»?",
            "Software" => $"Удалить программу «{RowString(row, "Программа")}»?",
            "Installed" => "Удалить запись об установке программы?",
            "Movements" => "Удалить запись о перемещении оборудования?",
            _ => "Удалить выбранную запись?"
        };

        if (!Messages.Confirm(text + "\n\nЕсли на запись ссылаются другие таблицы, удаление будет запрещено."))
            return;

        bool success = tag switch
        {
            "Models" => TryRun(() => _dictionaryService.DeleteModel(id)),
            "Statuses" => TryRun(() => _dictionaryService.DeleteStatus(id)),
            "Contracts" => TryRun(() => _dictionaryService.DeleteContract(id)),
            "Suppliers" => TryRun(() => _dictionaryService.DeleteSupplier(id)),
            "Software" => TryRun(() => _dictionaryService.DeleteSoftware(id)),
            "Installed" => TryRun(() => _dictionaryService.DeleteInstalledSoftware(id)),
            "Movements" => TryRun(() => _dictionaryService.DeleteMovement(id)),
            _ => false
        };

        if (success)
        {
            Messages.ShowInfo("Запись удалена.");
            ReloadAux(tag);
            if (tag == "Movements")
                LoadEquipment();
        }
    }

    private DataGrid? GetAuxGrid(string tag) => tag switch
    {
        "Models" => ModelsGrid,
        "Statuses" => StatusesGrid,
        "Contracts" => ContractsGrid,
        "Suppliers" => SuppliersGrid,
        "Software" => SoftwareGrid,
        "Installed" => InstalledGrid,
        "Movements" => MovementsGrid,
        _ => null
    };

    private void AuxGrid_AutoGeneratingColumn(object? sender, DataGridAutoGeneratingColumnEventArgs e)
    {
        if (e.PropertyName.StartsWith('_'))
            e.Cancel = true;
    }

    private static string RowString(DataRowView row, string column)
    {
        if (!row.Row.Table.Columns.Contains(column) || row[column] == DBNull.Value)
            return string.Empty;
        return Convert.ToString(row[column]) ?? string.Empty;
    }

    private static int RowInt(DataRowView row, string column)
    {
        if (!row.Row.Table.Columns.Contains(column) || row[column] == DBNull.Value)
            return 0;
        return Convert.ToInt32(row[column]);
    }

    private static DateTime? RowDate(DataRowView row, string column)
    {
        if (!row.Row.Table.Columns.Contains(column) || row[column] == DBNull.Value)
            return null;
        return row[column] is DateTime date ? date : null;
    }

    private static string GetString(IReadOnlyDictionary<string, object?> values, string key) =>
        values.TryGetValue(key, out object? value) ? Convert.ToString(value) ?? string.Empty : string.Empty;

    private static string? GetStringOrNull(IReadOnlyDictionary<string, object?> values, string key)
    {
        string value = GetString(values, key);
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static int GetInt(IReadOnlyDictionary<string, object?> values, string key) =>
        values.TryGetValue(key, out object? value) && value is not null ? Convert.ToInt32(value) : 0;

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
                "Сначала удалите или измените связанные записи в других таблицах.");
        }
        catch (Exception exception)
        {
            Messages.ShowDatabaseError(exception);
        }

        return false;
    }
}
