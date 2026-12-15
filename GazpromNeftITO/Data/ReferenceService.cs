using System.Data;
using GazpromNeftITO.Models;

namespace GazpromNeftITO.Data;

/// <summary>
/// Просмотр всех справочников и журналов. Доступен каждому авторизованному
/// сотруднику; редактирование выполняется на специализированных страницах.
/// </summary>
public interface IReferenceService
{
    IReadOnlyList<ReferenceTableInfo> GetTables();
    DataTable GetTable(ReferenceTable table);
}

public sealed class ReferenceService : IReferenceService
{
    private static readonly ReferenceTableInfo[] Tables =
    {
        new()
        {
            Table = ReferenceTable.Departments,
            Title = "Отделы",
            Description = "Структурные подразделения компании."
        },
        new()
        {
            Table = ReferenceTable.Positions,
            Title = "Должности",
            Description = "Штатные позиции сотрудников."
        },
        new()
        {
            Table = ReferenceTable.Categories,
            Title = "Категории",
            Description = "Категории оборудования: ноутбуки, системные блоки, мониторы, МФУ."
        },
        new()
        {
            Table = ReferenceTable.Manufacturers,
            Title = "Производители",
            Description = "Производители моделей оборудования."
        },
        new()
        {
            Table = ReferenceTable.Locations,
            Title = "Кабинеты",
            Description = "Помещения, в которых размещается оборудование."
        },
        new()
        {
            Table = ReferenceTable.Statuses,
            Title = "Статусы",
            Description = "Текущее состояние оборудования."
        },
        new()
        {
            Table = ReferenceTable.Suppliers,
            Title = "Поставщики",
            Description = "Контрагенты, поставляющие технику."
        },
        new()
        {
            Table = ReferenceTable.PurchaseContracts,
            Title = "Договоры",
            Description = "Договоры поставки оборудования."
        },
        new()
        {
            Table = ReferenceTable.SoftwareLicenses,
            Title = "Лицензии ПО",
            Description = "Программное обеспечение и сроки действия лицензий."
        },
        new()
        {
            Table = ReferenceTable.InstalledSoftware,
            Title = "Установленное ПО",
            Description = "Какое программное обеспечение установлено на оборудовании."
        },
        new()
        {
            Table = ReferenceTable.MovementLog,
            Title = "Перемещения",
            Description = "Журнал выдачи и возврата оборудования."
        }
    };

    private readonly IConnectionFactory _connectionFactory;

    public ReferenceService(IConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public IReadOnlyList<ReferenceTableInfo> GetTables() => Tables;

    public DataTable GetTable(ReferenceTable table)
    {
        string sql = table switch
        {
            ReferenceTable.Departments => """
                SELECT id_dept AS '_id', dept_name AS 'Отдел'
                FROM Departments ORDER BY dept_name
                """,
            ReferenceTable.Positions => """
                SELECT id_pos AS '_id', pos_name AS 'Должность'
                FROM Positions ORDER BY pos_name
                """,
            ReferenceTable.Categories => """
                SELECT id_cat AS '_id', cat_name AS 'Категория'
                FROM Categories ORDER BY cat_name
                """,
            ReferenceTable.Manufacturers => """
                SELECT id_manuf AS '_id', manuf_name AS 'Производитель'
                FROM Manufacturers ORDER BY manuf_name
                """,
            ReferenceTable.Locations => """
                SELECT id_loc AS '_id', room_number AS 'Кабинет',
                       COALESCE(description, '') AS 'Описание'
                FROM Locations ORDER BY room_number
                """,
            ReferenceTable.Statuses => """
                SELECT id_status AS '_id', status_name AS 'Статус'
                FROM Statuses ORDER BY status_name
                """,
            ReferenceTable.Suppliers => """
                SELECT id_supplier AS '_id', supplier_name AS 'Поставщик',
                       COALESCE(contact_person, '') AS 'Контактное лицо',
                       COALESCE(phone, '') AS 'Телефон',
                       COALESCE(email, '') AS 'Почта',
                       COALESCE(inn, '') AS 'ИНН'
                FROM Suppliers ORDER BY supplier_name
                """,
            ReferenceTable.PurchaseContracts => """
                SELECT pc.id_contract AS '_id', pc.contract_num AS 'Договор',
                       pc.contract_date AS 'Дата', sup.supplier_name AS 'Поставщик'
                FROM Purchase_Contracts pc
                JOIN Suppliers sup ON sup.id_supplier = pc.id_supplier
                ORDER BY pc.contract_date DESC, pc.contract_num
                """,
            ReferenceTable.SoftwareLicenses => """
                SELECT id_soft AS '_id', soft_name AS 'Программа',
                       COALESCE(license_key, '') AS 'Лицензионный ключ',
                       exp_date AS 'Действует до'
                FROM Software_Licenses ORDER BY soft_name
                """,
            ReferenceTable.InstalledSoftware => """
                SELECT ins.id_install AS '_id', e.inv_num AS 'Инв. номер',
                       CONCAT(ma.manuf_name, ' ', mo.model_name) AS 'Оборудование',
                       sl.soft_name AS 'Программа', ins.install_date AS 'Дата установки'
                FROM Installed_Software ins
                JOIN Equipment e ON e.id_equip = ins.id_equip
                JOIN Models mo ON mo.id_model = e.id_model
                JOIN Manufacturers ma ON ma.id_manuf = mo.id_manuf
                JOIN Software_Licenses sl ON sl.id_soft = ins.id_soft
                ORDER BY ins.install_date DESC, e.inv_num
                """,
            ReferenceTable.MovementLog => """
                SELECT ml.id_move AS '_id', e.inv_num AS 'Инв. номер',
                       CONCAT(ma.manuf_name, ' ', mo.model_name) AS 'Оборудование',
                       CONCAT_WS(' ', emp.last_name, emp.first_name, emp.patronymic) AS 'Сотрудник',
                       CONCAT(l.room_number, ' — ', COALESCE(l.description, '')) AS 'Кабинет',
                       ml.move_date AS 'Дата выдачи', ml.return_date AS 'Дата возврата'
                FROM Movement_Log ml
                JOIN Equipment e ON e.id_equip = ml.id_equip
                JOIN Models mo ON mo.id_model = e.id_model
                JOIN Manufacturers ma ON ma.id_manuf = mo.id_manuf
                JOIN Employees emp ON emp.id_emp = ml.id_emp
                JOIN Locations l ON l.id_loc = ml.id_loc
                ORDER BY ml.move_date DESC, ml.id_move DESC
                """,
            _ => throw new ArgumentOutOfRangeException(nameof(table), table, null)
        };

        return Db.Query(_connectionFactory, sql);
    }
}
