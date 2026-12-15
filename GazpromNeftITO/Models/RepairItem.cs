namespace GazpromNeftITO.Models;

/// <summary>
/// Запись истории ремонтов с данными оборудования для отображения.
/// </summary>
public sealed class RepairItem
{
    public int Id { get; set; }
    public int EquipmentId { get; set; }
    public string InventoryNumber { get; set; } = string.Empty;
    public string EquipmentName { get; set; } = string.Empty;
    public string? FaultDescription { get; set; }
    public decimal? RepairCost { get; set; }
    public DateTime? RepairDate { get; set; }
}

/// <summary>
/// Данные для создания или изменения записи о ремонте.
/// </summary>
public sealed class RepairEditModel
{
    public int EquipmentId { get; set; }
    public string? FaultDescription { get; set; }
    public decimal? RepairCost { get; set; }
    public DateTime? RepairDate { get; set; }
}
