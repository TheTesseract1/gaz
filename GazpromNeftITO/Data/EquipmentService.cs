using GazpromNeftITO.Logic;
using GazpromNeftITO.Models;
using MySqlConnector;

namespace GazpromNeftITO.Data;

/// <summary>
/// Работа с оборудованием. Изменять данные может только специалист ИТ-поддержки.
/// </summary>
public interface IEquipmentService
{
    List<EquipmentItem> GetAll(string? search = null, int? statusId = null, int? categoryId = null);
    List<LookupItem> GetModels();
    List<LookupItem> GetStatuses();
    List<LookupItem> GetContracts();
    List<LookupItem> GetCategories();
    List<LookupItem> GetManufacturers();
    List<LookupItem> GetSuppliers();
    List<LookupItem> GetEquipmentLookup();
    List<LookupItem> GetEmployees();
    List<LookupItem> GetLocations();
    List<LookupItem> GetSoftware();

    int AddEquipment(EquipmentEditModel equipment);
    void UpdateEquipment(int id, EquipmentEditModel equipment);
    void DeleteEquipment(int id);
}

public sealed class EquipmentService : IEquipmentService
{
    private const string SelectSql = """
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

    private readonly IConnectionFactory _connectionFactory;
    private readonly IAuthorizationService _authorization;

    public EquipmentService(IConnectionFactory connectionFactory, IAuthorizationService authorization)
    {
        _connectionFactory = connectionFactory;
        _authorization = authorization;
    }

    public List<EquipmentItem> GetAll(string? search = null, int? statusId = null, int? categoryId = null)
    {
        string sql = SelectSql;
        List<string> conditions = new();
        List<MySqlParameter> parameters = new();

        if (!string.IsNullOrWhiteSpace(search))
        {
            conditions.Add("""
                (e.inv_num LIKE @search
                 OR e.serial_num LIKE @search
                 OR mo.model_name LIKE @search
                 OR ma.manuf_name LIKE @search)
                """);
            parameters.Add(Db.P("@search", $"%{search.Trim()}%"));
        }

        if (statusId is > 0)
        {
            conditions.Add("e.id_status = @statusId");
            parameters.Add(Db.P("@statusId", statusId));
        }

        if (categoryId is > 0)
        {
            conditions.Add("mo.id_cat = @categoryId");
            parameters.Add(Db.P("@categoryId", categoryId));
        }

        if (conditions.Count > 0)
            sql += " WHERE " + string.Join(" AND ", conditions);

        sql += " ORDER BY e.inv_num";

        List<EquipmentItem> result = new();
        using MySqlConnection connection = Db.Open(_connectionFactory);
        using MySqlCommand command = new(sql, connection);
        foreach (MySqlParameter parameter in parameters)
            command.Parameters.Add(parameter);

        using MySqlDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new EquipmentItem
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

        return result;
    }

    public List<LookupItem> GetModels() =>
        Db.Lookup(_connectionFactory, """
            SELECT mo.id_model, CONCAT(ma.manuf_name, ' ', mo.model_name)
            FROM Models mo
            JOIN Manufacturers ma ON ma.id_manuf = mo.id_manuf
            ORDER BY ma.manuf_name, mo.model_name
            """);

    public List<LookupItem> GetStatuses() =>
        Db.Lookup(_connectionFactory, "SELECT id_status, status_name FROM Statuses ORDER BY status_name");

    public List<LookupItem> GetContracts() =>
        Db.Lookup(_connectionFactory, """
            SELECT pc.id_contract, CONCAT(pc.contract_num, ' — ', sup.supplier_name)
            FROM Purchase_Contracts pc
            JOIN Suppliers sup ON sup.id_supplier = pc.id_supplier
            ORDER BY pc.contract_num
            """);

    public List<LookupItem> GetCategories() =>
        Db.Lookup(_connectionFactory, "SELECT id_cat, cat_name FROM Categories ORDER BY cat_name");

    public List<LookupItem> GetManufacturers() =>
        Db.Lookup(_connectionFactory, "SELECT id_manuf, manuf_name FROM Manufacturers ORDER BY manuf_name");

    public List<LookupItem> GetSuppliers() =>
        Db.Lookup(_connectionFactory, "SELECT id_supplier, supplier_name FROM Suppliers ORDER BY supplier_name");

    public List<LookupItem> GetEquipmentLookup() =>
        Db.Lookup(_connectionFactory, """
            SELECT e.id_equip, CONCAT(e.inv_num, ' — ', ma.manuf_name, ' ', mo.model_name)
            FROM Equipment e
            JOIN Models mo ON mo.id_model = e.id_model
            JOIN Manufacturers ma ON ma.id_manuf = mo.id_manuf
            ORDER BY e.inv_num
            """);

    public List<LookupItem> GetEmployees() =>
        Db.Lookup(_connectionFactory, """
            SELECT id_emp, CONCAT_WS(' ', last_name, first_name, patronymic)
            FROM Employees
            ORDER BY last_name, first_name
            """);

    public List<LookupItem> GetLocations() =>
        Db.Lookup(_connectionFactory, """
            SELECT id_loc, CONCAT(room_number, ' — ', COALESCE(description, ''))
            FROM Locations
            ORDER BY room_number
            """);

    public List<LookupItem> GetSoftware() =>
        Db.Lookup(_connectionFactory, "SELECT id_soft, soft_name FROM Software_Licenses ORDER BY soft_name");

    public int AddEquipment(EquipmentEditModel equipment)
    {
        _authorization.EnsureCanManageEquipment();
        Validate(equipment);

        if (InventoryNumberExists(equipment.InventoryNumber, null))
            throw new InvalidOperationException("Оборудование с таким инвентарным номером уже существует.");

        const string sql = """
            INSERT INTO Equipment (inv_num, serial_num, id_model, id_status, id_contract)
            VALUES (@inventoryNumber, @serialNumber, @modelId, @statusId, @contractId)
            """;

        using MySqlConnection connection = Db.Open(_connectionFactory);
        using MySqlCommand command = new(sql, connection);
        AddEquipmentParameters(command, equipment);
        command.ExecuteNonQuery();
        return (int)command.LastInsertedId;
    }

    public void UpdateEquipment(int id, EquipmentEditModel equipment)
    {
        _authorization.EnsureCanManageEquipment();
        Validate(equipment);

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

        using MySqlConnection connection = Db.Open(_connectionFactory);
        using MySqlCommand command = new(sql, connection);
        AddEquipmentParameters(command, equipment);
        command.Parameters.AddWithValue("@id", id);
        command.ExecuteNonQuery();
    }

    public void DeleteEquipment(int id)
    {
        _authorization.EnsureCanManageEquipment();
        Db.Execute(_connectionFactory, "DELETE FROM Equipment WHERE id_equip = @id",
            new[] { Db.P("@id", id) });
    }

    private bool InventoryNumberExists(string inventoryNumber, int? excludeId)
    {
        const string sql = """
            SELECT COUNT(*)
            FROM Equipment
            WHERE inv_num = @inventoryNumber
              AND (@excludeId IS NULL OR id_equip <> @excludeId)
            """;
        object? result = Db.Scalar(_connectionFactory, sql,
            new[]
            {
                Db.P("@inventoryNumber", inventoryNumber.Trim()),
                Db.P("@excludeId", excludeId)
            });
        return Convert.ToInt32(result) > 0;
    }

    private static void Validate(EquipmentEditModel equipment)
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

    private static void AddEquipmentParameters(MySqlCommand command, EquipmentEditModel equipment)
    {
        command.Parameters.AddWithValue("@inventoryNumber", equipment.InventoryNumber.Trim());
        command.Parameters.AddWithValue("@serialNumber", equipment.SerialNumber.Trim());
        command.Parameters.AddWithValue("@modelId", equipment.ModelId);
        command.Parameters.AddWithValue("@statusId", equipment.StatusId);
        command.Parameters.AddWithValue("@contractId", equipment.ContractId);
    }
}
