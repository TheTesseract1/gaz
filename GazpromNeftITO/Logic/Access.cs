using GazpromNeftITO.Models;

namespace GazpromNeftITO.Logic;

/// <summary>
/// Правила доступа по должности и отделу сотрудника.
/// </summary>
public static class Access
{
    public static bool IsDepartmentHead =>
        Session.CurrentUser?.IsDepartmentHead == true;

    public static bool IsItSupport =>
        Session.CurrentUser?.IsItSupport == true;

    public static bool IsElectrician =>
        Session.CurrentUser?.IsElectrician == true;

    public static bool CanManageEmployees => IsDepartmentHead;
    public static bool CanManageEquipment => IsItSupport;
    public static bool CanManageRepairs => IsElectrician;

    public static string RoleTitle
    {
        get
        {
            if (IsDepartmentHead) return "Начальник отдела";
            if (IsItSupport) return "Специалист ИТ-поддержки";
            if (IsElectrician) return "Техник-электрик";
            return Session.CurrentUser?.PositionName ?? "Сотрудник";
        }
    }

    public static string RoleDescription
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

    public static void EnsureCanManageEmployees()
    {
        if (!CanManageEmployees)
            throw new UnauthorizedAccessException("Недостаточно прав для изменения сотрудников.");
    }

    public static void EnsureCanManageEquipment()
    {
        if (!CanManageEquipment)
            throw new UnauthorizedAccessException("Недостаточно прав для изменения оборудования.");
    }

    public static void EnsureCanManageRepairs()
    {
        if (!CanManageRepairs)
            throw new UnauthorizedAccessException("Недостаточно прав для изменения ремонтов.");
    }
}
