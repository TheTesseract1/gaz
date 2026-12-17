namespace GazpromNeftITO.Models;

/// <summary>
/// Сотрудник компании. Логин — это адрес электронной почты, пароль хранится в БД.
/// </summary>
public sealed class Employee
{
    public const string HeadPosition = "Начальник отдела";
    public const string ItSupportPosition = "Специалист ИТ-поддержки";
    public const string ElectricianPosition = "Техник-электрик";

    public int Id { get; set; }
    public string LastName { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string Patronymic { get; set; } = string.Empty;
    public int DepartmentId { get; set; }
    public int PositionId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string PositionName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;

    public string FullName =>
        string.Join(" ", new[] { LastName, FirstName, Patronymic }
            .Where(part => !string.IsNullOrWhiteSpace(part)));

    public string Initials
    {
        get
        {
            string first = string.IsNullOrWhiteSpace(FirstName) ? "" : FirstName[..1];
            string last = string.IsNullOrWhiteSpace(LastName) ? "" : LastName[..1];
            return $"{first}{last}".ToUpperInvariant();
        }
    }

    public bool IsDepartmentHead => Same(PositionName, HeadPosition);
    public bool IsItSupport => Same(PositionName, ItSupportPosition);
    public bool IsElectrician =>
        Same(PositionName, ElectricianPosition) || Same(DepartmentName, ElectricianPosition);

    private static bool Same(string? left, string right) =>
        string.Equals((left ?? string.Empty).Trim(), right, StringComparison.OrdinalIgnoreCase);
}
