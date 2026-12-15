namespace GazpromNeftITO.Models;

/// <summary>
/// Строка списка оборудования с расшифрованными справочными значениями.
/// </summary>
public sealed class EquipmentItem
{
    public int Id { get; set; }
    public string InventoryNumber { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public int ModelId { get; set; }
    public int StatusId { get; set; }
    public int ContractId { get; set; }
    public string ModelName { get; set; } = string.Empty;
    public string ManufacturerName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string StatusName { get; set; } = string.Empty;
    public string ContractNumber { get; set; } = string.Empty;
    public string SupplierName { get; set; } = string.Empty;
    public string? CurrentLocation { get; set; }
    public string? CurrentEmployee { get; set; }

    public string DisplayName =>
        string.IsNullOrWhiteSpace(ManufacturerName)
            ? ModelName
            : $"{ManufacturerName} {ModelName}";
}

/// <summary>
/// Данные, необходимые для создания или изменения единицы оборудования.
/// </summary>
public sealed class EquipmentEditModel
{
    public string InventoryNumber { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public int ModelId { get; set; }
    public int StatusId { get; set; }
    public int ContractId { get; set; }
}
