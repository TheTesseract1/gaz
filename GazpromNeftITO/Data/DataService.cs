using System.Data;
using GazpromNeftITO.Logic;
using GazpromNeftITO.Models;
using MySqlConnector;

namespace GazpromNeftITO.Data;

/// <summary>
/// Все запросы приложения к базе данных — в одном статическом классе,
/// как в методичке. Страницы вызывают методы напрямую: DataService.Get...
/// </summary>
public static class DataService
{
    // =========================================================
    // СОТРУДНИКИ И АВТОРИЗАЦИЯ
    // =========================================================

    /// <summary>
    /// Ищет сотрудника по почте и паролю. Возвращает null, если вход неверный.
    /// </summary>
    public static Employee? FindEmployee(string email, string password)
    {
        const string sql = """
            SELECT e.id_emp, e.first_name, e.last_name, e.patronymic,
                   e.id_dept, e.id_pos, e.phone, e.email, e.password,
                   d.dept_name, p.pos_name
            FROM Employees e
            JOIN Departments d ON d.id_dept = e.id_dept
            JOIN Positions p ON p.id_pos = e.id_pos
            WHERE e.email = @email AND e.password = @password
            LIMIT 1
            """;

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@email", email.Trim());
        command.Parameters.AddWithValue("@password", password);

        using MySqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
            return null;

        return ReadEmployee(reader);
    }

    /// <summary>
    /// Возвращает список сотрудников. Если search не пустой — фильтрует по ФИО,
    /// почте, должности или отделу.
    /// </summary>
    public static List<Employee> GetEmployees(string? search = null)
    {
        string sql = """
            SELECT e.id_emp, e.first_name, e.last_name, e.patronymic,
                   e.id_dept, e.id_pos, e.phone, e.email, e.password,
                   d.dept_name, p.pos_name
            FROM Employees e
            JOIN Departments d ON d.id_dept = e.id_dept
            JOIN Positions p ON p.id_pos = e.id_pos
            """;

        if (!string.IsNullOrWhiteSpace(search))
        {
            sql += """
                 WHERE e.last_name LIKE @search
                    OR e.first_name LIKE @search
                    OR e.patronymic LIKE @search
                    OR e.email LIKE @search
                    OR d.dept_name LIKE @search
                    OR p.pos_name LIKE @search
                """;
        }

        sql += " ORDER BY e.last_name, e.first_name, e.patronymic";

        List<Employee> employees = new List<Employee>();

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand(sql, connection);
        if (!string.IsNullOrWhiteSpace(search))
            command.Parameters.AddWithValue("@search", $"%{search.Trim()}%");

        using MySqlDataReader reader = command.ExecuteReader();
        while (reader.Read())
            employees.Add(ReadEmployee(reader));

        return employees;
    }

    public static List<LookupItem> GetDepartments()
    {
        List<LookupItem> items = new List<LookupItem>();

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand(
            "SELECT id_dept, dept_name FROM Departments ORDER BY dept_name", connection);
        using MySqlDataReader reader = command.ExecuteReader();

        while (reader.Read())
        {
            items.Add(new LookupItem
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1)
            });
        }

        return items;
    }

    public static List<LookupItem> GetPositions()
    {
        List<LookupItem> items = new List<LookupItem>();

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand(
            "SELECT id_pos, pos_name FROM Positions ORDER BY pos_name", connection);
        using MySqlDataReader reader = command.ExecuteReader();

        while (reader.Read())
        {
            items.Add(new LookupItem
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1)
            });
        }

        return items;
    }

    public static bool EmailExists(string email, int? excludeId = null)
    {
        const string sql = """
            SELECT COUNT(*)
            FROM Employees
            WHERE LOWER(email) = LOWER(@email)
              AND (@excludeId IS NULL OR id_emp <> @excludeId)
            """;

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@email", email.Trim());
        command.Parameters.AddWithValue("@excludeId", excludeId ?? (object)DBNull.Value);

        object? result = command.ExecuteScalar();
        return Convert.ToInt32(result) > 0;
    }

    public static void AddEmployee(Employee employee)
    {
        Access.EnsureCanManageEmployees();
        ValidateEmployee(employee, true);

        if (EmailExists(employee.Email))
            throw new InvalidOperationException("Сотрудник с такой электронной почтой уже существует.");

        const string sql = """
            INSERT INTO Employees
                (first_name, last_name, patronymic, id_dept, id_pos, phone, email, password)
            VALUES
                (@firstName, @lastName, @patronymic, @departmentId, @positionId, @phone, @email, @password)
            """;

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand(sql, connection);
        AddEmployeeParameters(command, employee);
        command.Parameters.AddWithValue("@password", employee.Password);
        command.ExecuteNonQuery();
    }

    public static void UpdateEmployee(Employee employee, string? newPassword = null)
    {
        Access.EnsureCanManageEmployees();
        ValidateEmployee(employee, false);

        if (EmailExists(employee.Email, employee.Id))
            throw new InvalidOperationException("Сотрудник с такой электронной почтой уже существует.");

        string passwordPart = string.IsNullOrWhiteSpace(newPassword)
            ? string.Empty
            : ", password = @password";

        string sql = $"""
            UPDATE Employees
            SET first_name = @firstName,
                last_name = @lastName,
                patronymic = @patronymic,
                id_dept = @departmentId,
                id_pos = @positionId,
                phone = @phone,
                email = @email
                {passwordPart}
            WHERE id_emp = @id
            """;

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand(sql, connection);
        AddEmployeeParameters(command, employee);
        command.Parameters.AddWithValue("@id", employee.Id);
        if (!string.IsNullOrWhiteSpace(newPassword))
            command.Parameters.AddWithValue("@password", newPassword);
        command.ExecuteNonQuery();
    }

    public static void DeleteEmployee(int id)
    {
        Access.EnsureCanManageEmployees();

        if (Session.CurrentUser?.Id == id)
            throw new InvalidOperationException("Нельзя удалить собственную учётную запись.");

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand(
            "DELETE FROM Employees WHERE id_emp = @id", connection);
        command.Parameters.AddWithValue("@id", id);
        command.ExecuteNonQuery();
    }

    private static Employee ReadEmployee(MySqlDataReader reader)
    {
        return new Employee
        {
            Id = reader.GetInt32("id_emp"),
            FirstName = reader.GetString("first_name"),
            LastName = reader.GetString("last_name"),
            Patronymic = reader.GetString("patronymic"),
            DepartmentId = reader.GetInt32("id_dept"),
            PositionId = reader.GetInt32("id_pos"),
            Phone = reader.IsDBNull(reader.GetOrdinal("phone"))
                ? null
                : reader.GetString("phone"),
            Email = reader.GetString("email"),
            Password = reader.GetString("password"),
            DepartmentName = reader.GetString("dept_name"),
            PositionName = reader.GetString("pos_name")
        };
    }

    private static void AddEmployeeParameters(MySqlCommand command, Employee employee)
    {
        command.Parameters.AddWithValue("@firstName", employee.FirstName.Trim());
        command.Parameters.AddWithValue("@lastName", employee.LastName.Trim());
        command.Parameters.AddWithValue("@patronymic", (employee.Patronymic ?? string.Empty).Trim());
        command.Parameters.AddWithValue("@departmentId", employee.DepartmentId);
        command.Parameters.AddWithValue("@positionId", employee.PositionId);
        command.Parameters.AddWithValue("@phone", string.IsNullOrWhiteSpace(employee.Phone)
            ? DBNull.Value
            : employee.Phone.Trim());
        command.Parameters.AddWithValue("@email", employee.Email.Trim());
    }

    private static void ValidateEmployee(Employee employee, bool requirePassword)
    {
        if (string.IsNullOrWhiteSpace(employee.LastName))
            throw new InvalidOperationException("Укажите фамилию сотрудника.");
        if (string.IsNullOrWhiteSpace(employee.FirstName))
            throw new InvalidOperationException("Укажите имя сотрудника.");
        if (string.IsNullOrWhiteSpace(employee.Email))
            throw new InvalidOperationException("Укажите электронную почту — она будет логином.");
        if (!employee.Email.Contains('@', StringComparison.Ordinal))
            throw new InvalidOperationException("Электронная почта указана неверно.");
        if (employee.DepartmentId <= 0)
            throw new InvalidOperationException("Выберите отдел.");
        if (employee.PositionId <= 0)
            throw new InvalidOperationException("Выберите должность.");
        if (requirePassword && string.IsNullOrWhiteSpace(employee.Password))
            throw new InvalidOperationException("Укажите пароль сотрудника.");

        if (employee.LastName.Trim().Length > 45)
            throw new InvalidOperationException("Фамилия не может быть длиннее 45 символов.");
        if (employee.FirstName.Trim().Length > 45)
            throw new InvalidOperationException("Имя не может быть длиннее 45 символов.");
        if ((employee.Patronymic ?? string.Empty).Trim().Length > 45)
            throw new InvalidOperationException("Отчество не может быть длиннее 45 символов.");
        if (employee.Email.Trim().Length > 100)
            throw new InvalidOperationException("Электронная почта не может быть длиннее 100 символов.");
        if ((employee.Phone ?? string.Empty).Trim().Length > 20)
            throw new InvalidOperationException("Телефон не может быть длиннее 20 символов.");
        if ((employee.Password ?? string.Empty).Length > 100)
            throw new InvalidOperationException("Пароль не может быть длиннее 100 символов.");
    }

    // =========================================================
    // ОБОРУДОВАНИЕ
    // =========================================================

    public static List<EquipmentItem> GetEquipment(string? search = null,
        int? statusId = null, int? categoryId = null)
    {
        string sql = """
            SELECT e.id_equip, e.inv_num, e.serial_num, e.id_model, e.id_status, e.id_contract,
                   mo.model_name, ma.manuf_name, cat.cat_name, st.status_name,
                   pc.contract_num, sup.supplier_name,
                   (SELECT CONCAT(l.room_number, ' — ', COALESCE(l.description, ''))
                    FROM Movement_Log ml
                    JOIN Locations l ON l.id_loc = ml.id_loc
                    WHERE ml.id_equip = e.id_equip AND ml.return_date IS NULL
                    ORDER BY ml.move_date DESC, ml.id_move DESC
                    LIMIT 1) AS current_location,
                   (SELECT CONCAT_WS(' ', emp.last_name, emp.first_name, emp.patronymic)
                    FROM Movement_Log ml
                    JOIN Employees emp ON emp.id_emp = ml.id_emp
                    WHERE ml.id_equip = e.id_equip AND ml.return_date IS NULL
                    ORDER BY ml.move_date DESC, ml.id_move DESC
                    LIMIT 1) AS current_employee
            FROM Equipment e
            JOIN Models mo ON mo.id_model = e.id_model
            JOIN Manufacturers ma ON ma.id_manuf = mo.id_manuf
            JOIN Categories cat ON cat.id_cat = mo.id_cat
            JOIN Statuses st ON st.id_status = e.id_status
            JOIN Purchase_Contracts pc ON pc.id_contract = e.id_contract
            JOIN Suppliers sup ON sup.id_supplier = pc.id_supplier
            """;

        List<string> conditions = new List<string>();

        if (!string.IsNullOrWhiteSpace(search))
        {
            conditions.Add("""
                (e.inv_num LIKE @search
                 OR e.serial_num LIKE @search
                 OR mo.model_name LIKE @search
                 OR ma.manuf_name LIKE @search)
                """);
        }

        if (statusId is > 0)
            conditions.Add("e.id_status = @statusId");

        if (categoryId is > 0)
            conditions.Add("mo.id_cat = @categoryId");

        if (conditions.Count > 0)
            sql += " WHERE " + string.Join(" AND ", conditions);

        sql += " ORDER BY e.inv_num";

        List<EquipmentItem> equipment = new List<EquipmentItem>();

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand(sql, connection);

        if (!string.IsNullOrWhiteSpace(search))
            command.Parameters.AddWithValue("@search", $"%{search.Trim()}%");
        if (statusId is > 0)
            command.Parameters.AddWithValue("@statusId", statusId);
        if (categoryId is > 0)
            command.Parameters.AddWithValue("@categoryId", categoryId);

        using MySqlDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            equipment.Add(new EquipmentItem
            {
                Id = reader.GetInt32("id_equip"),
                InventoryNumber = reader.GetString("inv_num"),
                SerialNumber = reader.GetString("serial_num"),
                ModelId = reader.GetInt32("id_model"),
                StatusId = reader.GetInt32("id_status"),
                ContractId = reader.GetInt32("id_contract"),
                ModelName = reader.GetString("model_name"),
                ManufacturerName = reader.GetString("manuf_name"),
                CategoryName = reader.GetString("cat_name"),
                StatusName = reader.GetString("status_name"),
                ContractNumber = reader.GetString("contract_num"),
                SupplierName = reader.GetString("supplier_name"),
                CurrentLocation = reader.IsDBNull(reader.GetOrdinal("current_location"))
                    ? null
                    : reader.GetString("current_location"),
                CurrentEmployee = reader.IsDBNull(reader.GetOrdinal("current_employee"))
                    ? null
                    : reader.GetString("current_employee")
            });
        }

        return equipment;
    }

    public static List<LookupItem> GetModels()
    {
        List<LookupItem> items = new List<LookupItem>();

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand("""
            SELECT mo.id_model, CONCAT(ma.manuf_name, ' ', mo.model_name)
            FROM Models mo
            JOIN Manufacturers ma ON ma.id_manuf = mo.id_manuf
            ORDER BY ma.manuf_name, mo.model_name
            """, connection);
        using MySqlDataReader reader = command.ExecuteReader();

        while (reader.Read())
            items.Add(new LookupItem { Id = reader.GetInt32(0), Name = reader.GetString(1) });

        return items;
    }

    public static List<LookupItem> GetStatuses()
    {
        return ReadLookup("SELECT id_status, status_name FROM Statuses ORDER BY status_name");
    }

    public static List<LookupItem> GetContracts()
    {
        return ReadLookup("""
            SELECT pc.id_contract, CONCAT(pc.contract_num, ' — ', sup.supplier_name)
            FROM Purchase_Contracts pc
            JOIN Suppliers sup ON sup.id_supplier = pc.id_supplier
            ORDER BY pc.contract_num
            """);
    }

    public static List<LookupItem> GetCategories()
    {
        return ReadLookup("SELECT id_cat, cat_name FROM Categories ORDER BY cat_name");
    }

    public static List<LookupItem> GetManufacturers()
    {
        return ReadLookup("SELECT id_manuf, manuf_name FROM Manufacturers ORDER BY manuf_name");
    }

    public static List<LookupItem> GetSuppliers()
    {
        return ReadLookup("SELECT id_supplier, supplier_name FROM Suppliers ORDER BY supplier_name");
    }

    public static List<LookupItem> GetEquipmentLookup()
    {
        return ReadLookup("""
            SELECT e.id_equip, CONCAT(e.inv_num, ' — ', ma.manuf_name, ' ', mo.model_name)
            FROM Equipment e
            JOIN Models mo ON mo.id_model = e.id_model
            JOIN Manufacturers ma ON ma.id_manuf = mo.id_manuf
            ORDER BY e.inv_num
            """);
    }

    public static List<LookupItem> GetEmployeesLookup()
    {
        return ReadLookup("""
            SELECT id_emp, CONCAT_WS(' ', last_name, first_name, patronymic)
            FROM Employees
            ORDER BY last_name, first_name
            """);
    }

    public static List<LookupItem> GetLocations()
    {
        return ReadLookup("""
            SELECT id_loc, CONCAT(room_number, ' — ', COALESCE(description, ''))
            FROM Locations
            ORDER BY room_number
            """);
    }

    public static List<LookupItem> GetSoftware()
    {
        return ReadLookup("SELECT id_soft, soft_name FROM Software_Licenses ORDER BY soft_name");
    }

    /// <summary>
    /// Универсальное чтение списка «идентификатор — имя» для ComboBox.
    /// </summary>
    private static List<LookupItem> ReadLookup(string sql)
    {
        List<LookupItem> items = new List<LookupItem>();

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand(sql, connection);
        using MySqlDataReader reader = command.ExecuteReader();

        while (reader.Read())
        {
            items.Add(new LookupItem
            {
                Id = reader.GetInt32(0),
                Name = reader.IsDBNull(1) ? string.Empty : reader.GetString(1)
            });
        }

        return items;
    }

    public static void AddEquipment(EquipmentEditModel equipment)
    {
        Access.EnsureCanManageEquipment();
        ValidateEquipment(equipment);

        if (InventoryNumberExists(equipment.InventoryNumber))
            throw new InvalidOperationException("Оборудование с таким инвентарным номером уже существует.");

        const string sql = """
            INSERT INTO Equipment (inv_num, serial_num, id_model, id_status, id_contract)
            VALUES (@inventoryNumber, @serialNumber, @modelId, @statusId, @contractId)
            """;

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand(sql, connection);
        AddEquipmentParameters(command, equipment);
        command.ExecuteNonQuery();
    }

    public static void UpdateEquipment(int id, EquipmentEditModel equipment)
    {
        Access.EnsureCanManageEquipment();
        ValidateEquipment(equipment);

        if (InventoryNumberExists(equipment.InventoryNumber, id))
            throw new InvalidOperationException("Оборудование с таким инвентарным номером уже существует.");

        const string sql = """
            UPDATE Equipment
            SET inv_num = @inventoryNumber,
                serial_num = @serialNumber,
                id_model = @modelId,
                id_status = @statusId,
                id_contract = @contractId
            WHERE id_equip = @id
            """;

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand(sql, connection);
        AddEquipmentParameters(command, equipment);
        command.Parameters.AddWithValue("@id", id);
        command.ExecuteNonQuery();
    }

    public static void DeleteEquipment(int id)
    {
        Access.EnsureCanManageEquipment();

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand(
            "DELETE FROM Equipment WHERE id_equip = @id", connection);
        command.Parameters.AddWithValue("@id", id);
        command.ExecuteNonQuery();
    }

    private static bool InventoryNumberExists(string inventoryNumber, int? excludeId = null)
    {
        const string sql = """
            SELECT COUNT(*)
            FROM Equipment
            WHERE inv_num = @inventoryNumber
              AND (@excludeId IS NULL OR id_equip <> @excludeId)
            """;

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@inventoryNumber", inventoryNumber.Trim());
        command.Parameters.AddWithValue("@excludeId", excludeId ?? (object)DBNull.Value);

        object? result = command.ExecuteScalar();
        return Convert.ToInt32(result) > 0;
    }

    private static void AddEquipmentParameters(MySqlCommand command, EquipmentEditModel equipment)
    {
        command.Parameters.AddWithValue("@inventoryNumber", equipment.InventoryNumber.Trim());
        command.Parameters.AddWithValue("@serialNumber", equipment.SerialNumber.Trim());
        command.Parameters.AddWithValue("@modelId", equipment.ModelId);
        command.Parameters.AddWithValue("@statusId", equipment.StatusId);
        command.Parameters.AddWithValue("@contractId", equipment.ContractId);
    }

    private static void ValidateEquipment(EquipmentEditModel equipment)
    {
        if (string.IsNullOrWhiteSpace(equipment.InventoryNumber))
            throw new InvalidOperationException("Укажите инвентарный номер.");
        if (string.IsNullOrWhiteSpace(equipment.SerialNumber))
            throw new InvalidOperationException("Укажите серийный номер.");
        if (equipment.ModelId <= 0)
            throw new InvalidOperationException("Выберите модель оборудования.");
        if (equipment.StatusId <= 0)
            throw new InvalidOperationException("Выберите статус.");
        if (equipment.ContractId <= 0)
            throw new InvalidOperationException("Выберите договор поставки.");

        if (equipment.InventoryNumber.Trim().Length > 50)
            throw new InvalidOperationException("Инвентарный номер не может быть длиннее 50 символов.");
        if (equipment.SerialNumber.Trim().Length > 50)
            throw new InvalidOperationException("Серийный номер не может быть длиннее 50 символов.");
    }

    // =========================================================
    // РЕМОНТЫ
    // =========================================================

    public static List<RepairItem> GetRepairs(string? search = null)
    {
        string sql = """
            SELECT rh.id_repair, rh.id_equip, e.inv_num,
                   CONCAT(ma.manuf_name, ' ', mo.model_name) AS equipment_name,
                   rh.fault_description, rh.repair_cost, rh.repair_date
            FROM Repair_History rh
            JOIN Equipment e ON e.id_equip = rh.id_equip
            JOIN Models mo ON mo.id_model = e.id_model
            JOIN Manufacturers ma ON ma.id_manuf = mo.id_manuf
            """;

        if (!string.IsNullOrWhiteSpace(search))
        {
            sql += """
                 WHERE e.inv_num LIKE @search
                    OR mo.model_name LIKE @search
                    OR ma.manuf_name LIKE @search
                    OR rh.fault_description LIKE @search
                """;
        }

        sql += " ORDER BY rh.repair_date DESC, rh.id_repair DESC";

        List<RepairItem> repairs = new List<RepairItem>();

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand(sql, connection);
        if (!string.IsNullOrWhiteSpace(search))
            command.Parameters.AddWithValue("@search", $"%{search.Trim()}%");

        using MySqlDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            repairs.Add(new RepairItem
            {
                Id = reader.GetInt32("id_repair"),
                EquipmentId = reader.GetInt32("id_equip"),
                InventoryNumber = reader.GetString("inv_num"),
                EquipmentName = reader.GetString("equipment_name"),
                FaultDescription = reader.IsDBNull(reader.GetOrdinal("fault_description"))
                    ? null
                    : reader.GetString("fault_description"),
                RepairCost = reader.IsDBNull(reader.GetOrdinal("repair_cost"))
                    ? null
                    : reader.GetDecimal("repair_cost"),
                RepairDate = reader.IsDBNull(reader.GetOrdinal("repair_date"))
                    ? null
                    : reader.GetDateTime("repair_date")
            });
        }

        return repairs;
    }

    public static void AddRepair(RepairEditModel repair)
    {
        Access.EnsureCanManageRepairs();
        ValidateRepair(repair);

        const string sql = """
            INSERT INTO Repair_History (id_equip, fault_description, repair_cost, repair_date)
            VALUES (@equipmentId, @faultDescription, @repairCost, @repairDate)
            """;

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand(sql, connection);
        AddRepairParameters(command, repair);
        command.ExecuteNonQuery();
    }

    public static void UpdateRepair(int id, RepairEditModel repair)
    {
        Access.EnsureCanManageRepairs();
        ValidateRepair(repair);

        const string sql = """
            UPDATE Repair_History
            SET id_equip = @equipmentId,
                fault_description = @faultDescription,
                repair_cost = @repairCost,
                repair_date = @repairDate
            WHERE id_repair = @id
            """;

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand(sql, connection);
        AddRepairParameters(command, repair);
        command.Parameters.AddWithValue("@id", id);
        command.ExecuteNonQuery();
    }

    public static void DeleteRepair(int id)
    {
        Access.EnsureCanManageRepairs();

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand(
            "DELETE FROM Repair_History WHERE id_repair = @id", connection);
        command.Parameters.AddWithValue("@id", id);
        command.ExecuteNonQuery();
    }

    public static void SetEquipmentStatus(int equipmentId, string statusName)
    {
        Access.EnsureCanManageRepairs();

        using MySqlConnection connection = Database.OpenConnection();

        using MySqlCommand findStatus = new MySqlCommand(
            "SELECT id_status FROM Statuses WHERE status_name = @name LIMIT 1", connection);
        findStatus.Parameters.AddWithValue("@name", statusName);
        object? statusId = findStatus.ExecuteScalar();

        if (statusId is null || statusId == DBNull.Value)
            throw new InvalidOperationException($"Статус «{statusName}» не найден в справочнике.");

        using MySqlCommand update = new MySqlCommand(
            "UPDATE Equipment SET id_status = @statusId WHERE id_equip = @id", connection);
        update.Parameters.AddWithValue("@statusId", Convert.ToInt32(statusId));
        update.Parameters.AddWithValue("@id", equipmentId);
        update.ExecuteNonQuery();
    }

    private static void AddRepairParameters(MySqlCommand command, RepairEditModel repair)
    {
        command.Parameters.AddWithValue("@equipmentId", repair.EquipmentId);
        command.Parameters.AddWithValue("@faultDescription",
            string.IsNullOrWhiteSpace(repair.FaultDescription) ? DBNull.Value : repair.FaultDescription.Trim());
        command.Parameters.AddWithValue("@repairCost", repair.RepairCost ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("@repairDate", repair.RepairDate ?? (object)DBNull.Value);
    }

    private static void ValidateRepair(RepairEditModel repair)
    {
        if (repair.EquipmentId <= 0)
            throw new InvalidOperationException("Выберите оборудование.");
        if (string.IsNullOrWhiteSpace(repair.FaultDescription))
            throw new InvalidOperationException("Опишите неисправность.");
        if (repair.RepairCost is < 0)
            throw new InvalidOperationException("Стоимость ремонта не может быть отрицательной.");
    }

    // =========================================================
    // СПРАВОЧНИКИ ОБОРУДОВАНИЯ
    // =========================================================

    public static DataTable GetModelsTable()
    {
        return ReadTable("""
            SELECT mo.id_model AS '_id',
                   mo.id_manuf AS '_manufacturerId',
                   mo.id_cat AS '_categoryId',
                   mo.model_name AS 'Модель',
                   ma.manuf_name AS 'Производитель',
                   c.cat_name AS 'Категория',
                   COALESCE(mo.specifications, '') AS 'Характеристики'
            FROM Models mo
            JOIN Manufacturers ma ON ma.id_manuf = mo.id_manuf
            JOIN Categories c ON c.id_cat = mo.id_cat
            ORDER BY ma.manuf_name, mo.model_name
            """);
    }

    public static void AddModel(string name, int manufacturerId, int categoryId, string? specifications)
    {
        Access.EnsureCanManageEquipment();
        ValidateName(name, "модели");

        const string sql = """
            INSERT INTO Models (model_name, id_manuf, id_cat, specifications)
            VALUES (@name, @manufacturerId, @categoryId, @specifications)
            """;

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@name", name.Trim());
        command.Parameters.AddWithValue("@manufacturerId", manufacturerId);
        command.Parameters.AddWithValue("@categoryId", categoryId);
        command.Parameters.AddWithValue("@specifications", NullIfEmpty(specifications));
        command.ExecuteNonQuery();
    }

    public static void UpdateModel(int id, string name, int manufacturerId, int categoryId,
        string? specifications)
    {
        Access.EnsureCanManageEquipment();
        ValidateName(name, "модели");

        const string sql = """
            UPDATE Models
            SET model_name = @name,
                id_manuf = @manufacturerId,
                id_cat = @categoryId,
                specifications = @specifications
            WHERE id_model = @id
            """;

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@name", name.Trim());
        command.Parameters.AddWithValue("@manufacturerId", manufacturerId);
        command.Parameters.AddWithValue("@categoryId", categoryId);
        command.Parameters.AddWithValue("@specifications", NullIfEmpty(specifications));
        command.Parameters.AddWithValue("@id", id);
        command.ExecuteNonQuery();
    }

    public static void DeleteModel(int id)
    {
        Access.EnsureCanManageEquipment();
        DeleteById("Models", "id_model", id);
    }

    public static DataTable GetStatusesTable()
    {
        return ReadTable("""
            SELECT id_status AS '_id', status_name AS 'Статус'
            FROM Statuses
            ORDER BY status_name
            """);
    }

    public static void AddStatus(string name)
    {
        Access.EnsureCanManageEquipment();
        ValidateName(name, "статуса");

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand(
            "INSERT INTO Statuses (status_name) VALUES (@name)", connection);
        command.Parameters.AddWithValue("@name", name.Trim());
        command.ExecuteNonQuery();
    }

    public static void UpdateStatus(int id, string name)
    {
        Access.EnsureCanManageEquipment();
        ValidateName(name, "статуса");

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand(
            "UPDATE Statuses SET status_name = @name WHERE id_status = @id", connection);
        command.Parameters.AddWithValue("@name", name.Trim());
        command.Parameters.AddWithValue("@id", id);
        command.ExecuteNonQuery();
    }

    public static void DeleteStatus(int id)
    {
        Access.EnsureCanManageEquipment();
        DeleteById("Statuses", "id_status", id);
    }

    public static DataTable GetContractsTable()
    {
        return ReadTable("""
            SELECT pc.id_contract AS '_id',
                   pc.id_supplier AS '_supplierId',
                   pc.contract_num AS 'Договор',
                   pc.contract_date AS 'Дата',
                   sup.supplier_name AS 'Поставщик'
            FROM Purchase_Contracts pc
            JOIN Suppliers sup ON sup.id_supplier = pc.id_supplier
            ORDER BY pc.contract_date DESC, pc.contract_num
            """);
    }

    public static void AddContract(string number, DateTime? date, int supplierId)
    {
        Access.EnsureCanManageEquipment();
        ValidateName(number, "договора");

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand("""
            INSERT INTO Purchase_Contracts (contract_num, contract_date, id_supplier)
            VALUES (@number, @date, @supplierId)
            """, connection);
        command.Parameters.AddWithValue("@number", number.Trim());
        command.Parameters.AddWithValue("@date", date ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("@supplierId", supplierId);
        command.ExecuteNonQuery();
    }

    public static void UpdateContract(int id, string number, DateTime? date, int supplierId)
    {
        Access.EnsureCanManageEquipment();
        ValidateName(number, "договора");

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand("""
            UPDATE Purchase_Contracts
            SET contract_num = @number, contract_date = @date, id_supplier = @supplierId
            WHERE id_contract = @id
            """, connection);
        command.Parameters.AddWithValue("@number", number.Trim());
        command.Parameters.AddWithValue("@date", date ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("@supplierId", supplierId);
        command.Parameters.AddWithValue("@id", id);
        command.ExecuteNonQuery();
    }

    public static void DeleteContract(int id)
    {
        Access.EnsureCanManageEquipment();
        DeleteById("Purchase_Contracts", "id_contract", id);
    }

    public static DataTable GetSuppliersTable()
    {
        return ReadTable("""
            SELECT id_supplier AS '_id',
                   supplier_name AS 'Поставщик',
                   COALESCE(contact_person, '') AS 'Контактное лицо',
                   COALESCE(phone, '') AS 'Телефон',
                   COALESCE(email, '') AS 'Почта',
                   COALESCE(inn, '') AS 'ИНН'
            FROM Suppliers
            ORDER BY supplier_name
            """);
    }

    public static void AddSupplier(string name, string? contactPerson, string? phone,
        string? email, string? inn)
    {
        Access.EnsureCanManageEquipment();
        ValidateName(name, "поставщика");

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand("""
            INSERT INTO Suppliers (supplier_name, contact_person, phone, email, inn)
            VALUES (@name, @contactPerson, @phone, @email, @inn)
            """, connection);
        command.Parameters.AddWithValue("@name", name.Trim());
        command.Parameters.AddWithValue("@contactPerson", NullIfEmpty(contactPerson));
        command.Parameters.AddWithValue("@phone", NullIfEmpty(phone));
        command.Parameters.AddWithValue("@email", NullIfEmpty(email));
        command.Parameters.AddWithValue("@inn", NullIfEmpty(inn));
        command.ExecuteNonQuery();
    }

    public static void UpdateSupplier(int id, string name, string? contactPerson, string? phone,
        string? email, string? inn)
    {
        Access.EnsureCanManageEquipment();
        ValidateName(name, "поставщика");

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand("""
            UPDATE Suppliers
            SET supplier_name = @name, contact_person = @contactPerson,
                phone = @phone, email = @email, inn = @inn
            WHERE id_supplier = @id
            """, connection);
        command.Parameters.AddWithValue("@name", name.Trim());
        command.Parameters.AddWithValue("@contactPerson", NullIfEmpty(contactPerson));
        command.Parameters.AddWithValue("@phone", NullIfEmpty(phone));
        command.Parameters.AddWithValue("@email", NullIfEmpty(email));
        command.Parameters.AddWithValue("@inn", NullIfEmpty(inn));
        command.Parameters.AddWithValue("@id", id);
        command.ExecuteNonQuery();
    }

    public static void DeleteSupplier(int id)
    {
        Access.EnsureCanManageEquipment();
        DeleteById("Suppliers", "id_supplier", id);
    }

    public static DataTable GetSoftwareTable()
    {
        return ReadTable("""
            SELECT id_soft AS '_id',
                   soft_name AS 'Программа',
                   COALESCE(license_key, '') AS 'Лицензионный ключ',
                   exp_date AS 'Действует до'
            FROM Software_Licenses
            ORDER BY soft_name
            """);
    }

    public static void AddSoftware(string name, string? licenseKey, DateTime? expirationDate)
    {
        Access.EnsureCanManageEquipment();
        ValidateName(name, "программы");

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand("""
            INSERT INTO Software_Licenses (soft_name, license_key, exp_date)
            VALUES (@name, @licenseKey, @expirationDate)
            """, connection);
        command.Parameters.AddWithValue("@name", name.Trim());
        command.Parameters.AddWithValue("@licenseKey", NullIfEmpty(licenseKey));
        command.Parameters.AddWithValue("@expirationDate", expirationDate ?? (object)DBNull.Value);
        command.ExecuteNonQuery();
    }

    public static void UpdateSoftware(int id, string name, string? licenseKey,
        DateTime? expirationDate)
    {
        Access.EnsureCanManageEquipment();
        ValidateName(name, "программы");

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand("""
            UPDATE Software_Licenses
            SET soft_name = @name, license_key = @licenseKey, exp_date = @expirationDate
            WHERE id_soft = @id
            """, connection);
        command.Parameters.AddWithValue("@name", name.Trim());
        command.Parameters.AddWithValue("@licenseKey", NullIfEmpty(licenseKey));
        command.Parameters.AddWithValue("@expirationDate", expirationDate ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("@id", id);
        command.ExecuteNonQuery();
    }

    public static void DeleteSoftware(int id)
    {
        Access.EnsureCanManageEquipment();
        DeleteById("Software_Licenses", "id_soft", id);
    }

    public static DataTable GetInstalledSoftwareTable()
    {
        return ReadTable("""
            SELECT ins.id_install AS '_id',
                   ins.id_equip AS '_equipmentId',
                   ins.id_soft AS '_softwareId',
                   e.inv_num AS 'Инв. номер',
                   CONCAT(ma.manuf_name, ' ', mo.model_name) AS 'Оборудование',
                   sl.soft_name AS 'Программа',
                   ins.install_date AS 'Дата установки'
            FROM Installed_Software ins
            JOIN Equipment e ON e.id_equip = ins.id_equip
            JOIN Models mo ON mo.id_model = e.id_model
            JOIN Manufacturers ma ON ma.id_manuf = mo.id_manuf
            JOIN Software_Licenses sl ON sl.id_soft = ins.id_soft
            ORDER BY ins.install_date DESC, e.inv_num
            """);
    }

    public static void AddInstalledSoftware(int equipmentId, int softwareId, DateTime? installDate)
    {
        Access.EnsureCanManageEquipment();

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand("""
            INSERT INTO Installed_Software (id_equip, id_soft, install_date)
            VALUES (@equipmentId, @softwareId, @installDate)
            """, connection);
        command.Parameters.AddWithValue("@equipmentId", equipmentId);
        command.Parameters.AddWithValue("@softwareId", softwareId);
        command.Parameters.AddWithValue("@installDate", installDate ?? (object)DBNull.Value);
        command.ExecuteNonQuery();
    }

    public static void DeleteInstalledSoftware(int id)
    {
        Access.EnsureCanManageEquipment();
        DeleteById("Installed_Software", "id_install", id);
    }

    public static DataTable GetMovementsTable()
    {
        return ReadTable("""
            SELECT ml.id_move AS '_id',
                   ml.id_equip AS '_equipmentId',
                   ml.id_emp AS '_employeeId',
                   ml.id_loc AS '_locationId',
                   e.inv_num AS 'Инв. номер',
                   CONCAT(ma.manuf_name, ' ', mo.model_name) AS 'Оборудование',
                   CONCAT_WS(' ', emp.last_name, emp.first_name, emp.patronymic) AS 'Сотрудник',
                   CONCAT(l.room_number, ' — ', COALESCE(l.description, '')) AS 'Кабинет',
                   ml.move_date AS 'Дата выдачи',
                   ml.return_date AS 'Дата возврата'
            FROM Movement_Log ml
            JOIN Equipment e ON e.id_equip = ml.id_equip
            JOIN Models mo ON mo.id_model = e.id_model
            JOIN Manufacturers ma ON ma.id_manuf = mo.id_manuf
            JOIN Employees emp ON emp.id_emp = ml.id_emp
            JOIN Locations l ON l.id_loc = ml.id_loc
            ORDER BY ml.move_date DESC, ml.id_move DESC
            """);
    }

    public static void AddMovement(int equipmentId, int employeeId, int locationId,
        DateTime? moveDate, DateTime? returnDate)
    {
        Access.EnsureCanManageEquipment();
        ValidateDates(moveDate, returnDate);

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand("""
            INSERT INTO Movement_Log (id_equip, id_emp, id_loc, move_date, return_date)
            VALUES (@equipmentId, @employeeId, @locationId, @moveDate, @returnDate)
            """, connection);
        command.Parameters.AddWithValue("@equipmentId", equipmentId);
        command.Parameters.AddWithValue("@employeeId", employeeId);
        command.Parameters.AddWithValue("@locationId", locationId);
        command.Parameters.AddWithValue("@moveDate", moveDate ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("@returnDate", returnDate ?? (object)DBNull.Value);
        command.ExecuteNonQuery();
    }

    public static void UpdateMovement(int id, int equipmentId, int employeeId, int locationId,
        DateTime? moveDate, DateTime? returnDate)
    {
        Access.EnsureCanManageEquipment();
        ValidateDates(moveDate, returnDate);

        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand("""
            UPDATE Movement_Log
            SET id_equip = @equipmentId,
                id_emp = @employeeId,
                id_loc = @locationId,
                move_date = @moveDate,
                return_date = @returnDate
            WHERE id_move = @id
            """, connection);
        command.Parameters.AddWithValue("@equipmentId", equipmentId);
        command.Parameters.AddWithValue("@employeeId", employeeId);
        command.Parameters.AddWithValue("@locationId", locationId);
        command.Parameters.AddWithValue("@moveDate", moveDate ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("@returnDate", returnDate ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("@id", id);
        command.ExecuteNonQuery();
    }

    public static void DeleteMovement(int id)
    {
        Access.EnsureCanManageEquipment();
        DeleteById("Movement_Log", "id_move", id);
    }

    // =========================================================
    // ОБЩИЕ ТАБЛИЦЫ (страница «Все справочники»)
    // =========================================================

    private static readonly ReferenceTableInfo[] ReferenceTables =
    {
        new() { Table = ReferenceTable.Departments, Title = "Отделы",
            Description = "Структурные подразделения компании." },
        new() { Table = ReferenceTable.Positions, Title = "Должности",
            Description = "Штатные позиции сотрудников." },
        new() { Table = ReferenceTable.Categories, Title = "Категории",
            Description = "Категории оборудования: ноутбуки, системные блоки, мониторы, МФУ." },
        new() { Table = ReferenceTable.Manufacturers, Title = "Производители",
            Description = "Производители моделей оборудования." },
        new() { Table = ReferenceTable.Locations, Title = "Кабинеты",
            Description = "Помещения, в которых размещается оборудование." },
        new() { Table = ReferenceTable.Statuses, Title = "Статусы",
            Description = "Текущее состояние оборудования." },
        new() { Table = ReferenceTable.Suppliers, Title = "Поставщики",
            Description = "Контрагенты, поставляющие технику." },
        new() { Table = ReferenceTable.PurchaseContracts, Title = "Договоры",
            Description = "Договоры поставки оборудования." },
        new() { Table = ReferenceTable.SoftwareLicenses, Title = "Лицензии ПО",
            Description = "Программное обеспечение и сроки действия лицензий." },
        new() { Table = ReferenceTable.InstalledSoftware, Title = "Установленное ПО",
            Description = "Какое программное обеспечение установлено на оборудовании." },
        new() { Table = ReferenceTable.MovementLog, Title = "Перемещения",
            Description = "Журнал выдачи и возврата оборудования." }
    };

    public static IReadOnlyList<ReferenceTableInfo> GetReferenceTables()
    {
        return ReferenceTables;
    }

    public static DataTable GetReferenceTable(ReferenceTable table)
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

        return ReadTable(sql);
    }

    // =========================================================
    // ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ (универсальные)
    // =========================================================

    /// <summary>
    /// Читает SQL-запрос в DataTable — удобно для DataGrid.
    /// </summary>
    private static DataTable ReadTable(string sql)
    {
        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand(sql, connection);
        using MySqlDataAdapter adapter = new MySqlDataAdapter(command);

        DataTable table = new DataTable();
        adapter.Fill(table);
        return table;
    }

    /// <summary>
    /// Удаляет строку по имени таблицы и столбца. Используется только
    /// для внутренних вызовов с заранее известными именами.
    /// </summary>
    private static void DeleteById(string table, string idColumn, int id)
    {
        using MySqlConnection connection = Database.OpenConnection();
        using MySqlCommand command = new MySqlCommand(
            $"DELETE FROM {table} WHERE {idColumn} = @id", connection);
        command.Parameters.AddWithValue("@id", id);
        command.ExecuteNonQuery();
    }

    private static object NullIfEmpty(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? DBNull.Value : value.Trim();
    }

    private static void ValidateName(string? value, string entity)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException($"Укажите название {entity}.");
    }

    private static void ValidateDates(DateTime? moveDate, DateTime? returnDate)
    {
        if (moveDate is null)
            throw new InvalidOperationException("Укажите дату выдачи оборудования.");
        if (returnDate is not null && returnDate < moveDate)
            throw new InvalidOperationException("Дата возврата не может быть раньше даты выдачи.");
    }
}
