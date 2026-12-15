namespace GazpromNeftITO.Models;

/// <summary>
/// Перечень таблиц, доступных для просмотра на странице «Справочники».
/// </summary>
public enum ReferenceTable
{
    Departments,
    Positions,
    Categories,
    Manufacturers,
    Locations,
    Statuses,
    Suppliers,
    PurchaseContracts,
    SoftwareLicenses,
    InstalledSoftware,
    MovementLog
}

public sealed class ReferenceTableInfo
{
    public ReferenceTable Table { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
}
