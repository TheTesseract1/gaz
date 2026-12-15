using GazpromNeftITO.Models;

namespace GazpromNeftITO.Logic;

/// <summary>
/// Правила доступа, зависящие от должности и отдела сотрудника.
/// </summary>
public interface IAuthorizationService
{
    Employee? CurrentUser { get; }
    bool IsAuthenticated { get; }
    bool IsDepartmentHead { get; }
    bool IsItSupport { get; }
    bool IsElectrician { get; }

    bool CanManageEmployees { get; }
    bool CanManageEquipment { get; }
    bool CanManageRepairs { get; }
    bool CanViewAllData { get; }

    string RoleTitle { get; }
    string RoleDescription { get; }

    void EnsureCanManageEmployees();
    void EnsureCanManageEquipment();
    void EnsureCanManageRepairs();
}

/// <summary>
/// Реализация матрицы прав. Проверка идёт по названию должности, а для техника —
/// дополнительно по названию отдела: в исходном дампе «Техник-электрик» хранится
/// в таблице Departments.
/// </summary>
public sealed class AuthorizationService : IAuthorizationService
{
    private const int HeadPositionId = 5;
    private const int ItSupportPositionId = 1;

    public Employee? CurrentUser => Session.CurrentUser;
    public bool IsAuthenticated => CurrentUser is not null;

    public bool IsDepartmentHead =>
        HasPosition("Начальник отдела") || CurrentUser?.PositionId == HeadPositionId;

    public bool IsItSupport =>
        HasPosition("Специалист ИТ-поддержки") || CurrentUser?.PositionId == ItSupportPositionId;

    public bool IsElectrician =>
        HasPosition("Техник-электрик") || HasDepartment("Техник-электрик");

    public bool CanManageEmployees => IsDepartmentHead;
    public bool CanManageEquipment => IsItSupport;
    public bool CanManageRepairs => IsElectrician;
    public bool CanViewAllData => IsAuthenticated;

    public string RoleTitle
    {
        get
        {
            if (IsDepartmentHead) return "Начальник отдела";
            if (IsItSupport) return "Специалист ИТ-поддержки";
            if (IsElectrician) return "Техник-электрик";
            return CurrentUser?.PositionName ?? "Сотрудник";
        }
    }

    public string RoleDescription
    {
        get
        {
            if (IsDepartmentHead)
                return "Доступно: добавление сотрудников с указанием должности и просмотр всех данных компании.";
            if (IsItSupport)
                return "Доступно: добавление и изменение оборудования, моделей, статусов, договоров, поставщиков, ПО и перемещений.";
            if (IsElectrician)
                return "Доступно: добавление и изменение истории ремонтов оборудования.";
            return "Доступен просмотр оборудования, ремонтов, сотрудников и всех справочников без права изменения.";
        }
    }

    public void EnsureCanManageEmployees()
    {
        if (!CanManageEmployees)
            throw new UnauthorizedAccessException("Недостаточно прав для изменения сотрудников.");
    }

    public void EnsureCanManageEquipment()
    {
        if (!CanManageEquipment)
            throw new UnauthorizedAccessException("Недостаточно прав для изменения оборудования.");
    }

    public void EnsureCanManageRepairs()
    {
        if (!CanManageRepairs)
            throw new UnauthorizedAccessException("Недостаточно прав для изменения ремонтов.");
    }

    private bool HasPosition(string expected) =>
        string.Equals(Normalize(CurrentUser?.PositionName), Normalize(expected), StringComparison.OrdinalIgnoreCase);

    private bool HasDepartment(string expected) =>
        string.Equals(Normalize(CurrentUser?.DepartmentName), Normalize(expected), StringComparison.OrdinalIgnoreCase);

    private static string Normalize(string? value) =>
        (value ?? string.Empty).Trim().Replace('ё', 'е').Replace('Ё', 'Е');
}
