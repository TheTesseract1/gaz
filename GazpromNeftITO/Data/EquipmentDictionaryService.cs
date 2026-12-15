using System.Data;
using GazpromNeftITO.Logic;
using MySqlConnector;

namespace GazpromNeftITO.Data;

/// <summary>
/// Справочники и журналы, связанные с оборудованием. Интерфейс выделен
/// отдельно от IEquipmentService, чтобы не заставлять страницы зависеть
/// от ненужных им методов (принцип разделения интерфейсов).
/// </summary>
public interface IEquipmentDictionaryService
{
    DataTable GetModelsTable();
    int AddModel(string name, int manufacturerId, int categoryId, string? specifications);
    void UpdateModel(int id, string name, int manufacturerId, int categoryId, string? specifications);
    void DeleteModel(int id);

    DataTable GetStatusesTable();
    int AddStatus(string name);
    void UpdateStatus(int id, string name);
    void DeleteStatus(int id);

    DataTable GetContractsTable();
    int AddContract(string number, DateTime? date, int supplierId);
    void UpdateContract(int id, string number, DateTime? date, int supplierId);
    void DeleteContract(int id);

    DataTable GetSuppliersTable();
    int AddSupplier(string name, string? contactPerson, string? phone, string? email, string? inn);
    void UpdateSupplier(int id, string name, string? contactPerson, string? phone, string? email, string? inn);
    void DeleteSupplier(int id);

    DataTable GetSoftwareTable();
    int AddSoftware(string name, string? licenseKey, DateTime? expirationDate);
    void UpdateSoftware(int id, string name, string? licenseKey, DateTime? expirationDate);
    void DeleteSoftware(int id);

    DataTable GetInstalledSoftwareTable();
    int AddInstalledSoftware(int equipmentId, int softwareId, DateTime? installDate);
    void DeleteInstalledSoftware(int id);

    DataTable GetMovementsTable();
    int AddMovement(int equipmentId, int employeeId, int locationId, DateTime? moveDate, DateTime? returnDate);
    void UpdateMovement(int id, int equipmentId, int employeeId, int locationId, DateTime? moveDate, DateTime? returnDate);
    void DeleteMovement(int id);
}

public sealed class EquipmentDictionaryService : IEquipmentDictionaryService
{
    private readonly IConnectionFactory _connectionFactory;
    private readonly IAuthorizationService _authorization;

    public EquipmentDictionaryService(IConnectionFactory connectionFactory, IAuthorizationService authorization)
    {
        _connectionFactory = connectionFactory;
        _authorization = authorization;
    }

    public DataTable GetModelsTable() => Db.Query(_connectionFactory, """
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

    public int AddModel(string name, int manufacturerId, int categoryId, string? specifications)
    {
        _authorization.EnsureCanManageEquipment();
        ValidateName(name, "модели");

        const string sql = """
            INSERT INTO Models (model_name, id_manuf, id_cat, specifications)
            VALUES (@name, @manufacturerId, @categoryId, @specifications)
            """;

        using MySqlConnection connection = Db.Open(_connectionFactory);
        using MySqlCommand command = new(sql, connection);
        command.Parameters.AddWithValue("@name", name.Trim());
        command.Parameters.AddWithValue("@manufacturerId", manufacturerId);
        command.Parameters.AddWithValue("@categoryId", categoryId);
        command.Parameters.AddWithValue("@specifications", string.IsNullOrWhiteSpace(specifications)
            ? DBNull.Value
            : specifications.Trim());
        command.ExecuteNonQuery();
        return (int)command.LastInsertedId;
    }

    public void UpdateModel(int id, string name, int manufacturerId, int categoryId, string? specifications)
    {
        _authorization.EnsureCanManageEquipment();
        ValidateName(name, "модели");

        const string sql = """
            UPDATE Models
            SET model_name = @name,
                id_manuf = @manufacturerId,
                id_cat = @categoryId,
                specifications = @specifications
            WHERE id_model = @id
            """;

        Db.Execute(_connectionFactory, sql,
            new[]
            {
                Db.P("@name", name.Trim()),
                Db.P("@manufacturerId", manufacturerId),
                Db.P("@categoryId", categoryId),
                Db.P("@specifications", string.IsNullOrWhiteSpace(specifications) ? null : specifications.Trim()),
                Db.P("@id", id)
            });
    }

    public void DeleteModel(int id)
    {
        _authorization.EnsureCanManageEquipment();
        Db.Execute(_connectionFactory, "DELETE FROM Models WHERE id_model = @id",
            new[] { Db.P("@id", id) });
    }

    public DataTable GetStatusesTable() => Db.Query(_connectionFactory, """
        SELECT id_status AS '_id', status_name AS 'Статус'
        FROM Statuses
        ORDER BY status_name
        """);

    public int AddStatus(string name)
    {
        _authorization.EnsureCanManageEquipment();
        ValidateName(name, "статуса");

        using MySqlConnection connection = Db.Open(_connectionFactory);
        using MySqlCommand command = new("INSERT INTO Statuses (status_name) VALUES (@name)", connection);
        command.Parameters.AddWithValue("@name", name.Trim());
        command.ExecuteNonQuery();
        return (int)command.LastInsertedId;
    }

    public void UpdateStatus(int id, string name)
    {
        _authorization.EnsureCanManageEquipment();
        ValidateName(name, "статуса");
        Db.Execute(_connectionFactory, "UPDATE Statuses SET status_name = @name WHERE id_status = @id",
            new[] { Db.P("@name", name.Trim()), Db.P("@id", id) });
    }

    public void DeleteStatus(int id)
    {
        _authorization.EnsureCanManageEquipment();
        Db.Execute(_connectionFactory, "DELETE FROM Statuses WHERE id_status = @id",
            new[] { Db.P("@id", id) });
    }

    public DataTable GetContractsTable() => Db.Query(_connectionFactory, """
        SELECT pc.id_contract AS '_id',
               pc.id_supplier AS '_supplierId',
               pc.contract_num AS 'Договор',
               pc.contract_date AS 'Дата',
               sup.supplier_name AS 'Поставщик'
        FROM Purchase_Contracts pc
        JOIN Suppliers sup ON sup.id_supplier = pc.id_supplier
        ORDER BY pc.contract_date DESC, pc.contract_num
        """);

    public int AddContract(string number, DateTime? date, int supplierId)
    {
        _authorization.EnsureCanManageEquipment();
        ValidateName(number, "договора");

        using MySqlConnection connection = Db.Open(_connectionFactory);
        using MySqlCommand command = new("""
            INSERT INTO Purchase_Contracts (contract_num, contract_date, id_supplier)
            VALUES (@number, @date, @supplierId)
            """, connection);
        command.Parameters.AddWithValue("@number", number.Trim());
        command.Parameters.AddWithValue("@date", date ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("@supplierId", supplierId);
        command.ExecuteNonQuery();
        return (int)command.LastInsertedId;
    }

    public void UpdateContract(int id, string number, DateTime? date, int supplierId)
    {
        _authorization.EnsureCanManageEquipment();
        ValidateName(number, "договора");
        Db.Execute(_connectionFactory, """
            UPDATE Purchase_Contracts
            SET contract_num = @number, contract_date = @date, id_supplier = @supplierId
            WHERE id_contract = @id
            """,
            new[]
            {
                Db.P("@number", number.Trim()),
                Db.P("@date", date),
                Db.P("@supplierId", supplierId),
                Db.P("@id", id)
            });
    }

    public void DeleteContract(int id)
    {
        _authorization.EnsureCanManageEquipment();
        Db.Execute(_connectionFactory, "DELETE FROM Purchase_Contracts WHERE id_contract = @id",
            new[] { Db.P("@id", id) });
    }

    public DataTable GetSuppliersTable() => Db.Query(_connectionFactory, """
        SELECT id_supplier AS '_id',
               supplier_name AS 'Поставщик',
               COALESCE(contact_person, '') AS 'Контактное лицо',
               COALESCE(phone, '') AS 'Телефон',
               COALESCE(email, '') AS 'Почта',
               COALESCE(inn, '') AS 'ИНН'
        FROM Suppliers
        ORDER BY supplier_name
        """);

    public int AddSupplier(string name, string? contactPerson, string? phone, string? email, string? inn)
    {
        _authorization.EnsureCanManageEquipment();
        ValidateName(name, "поставщика");

        using MySqlConnection connection = Db.Open(_connectionFactory);
        using MySqlCommand command = new("""
            INSERT INTO Suppliers (supplier_name, contact_person, phone, email, inn)
            VALUES (@name, @contactPerson, @phone, @email, @inn)
            """, connection);
        command.Parameters.AddWithValue("@name", name.Trim());
        command.Parameters.AddWithValue("@contactPerson", NullIfEmpty(contactPerson));
        command.Parameters.AddWithValue("@phone", NullIfEmpty(phone));
        command.Parameters.AddWithValue("@email", NullIfEmpty(email));
        command.Parameters.AddWithValue("@inn", NullIfEmpty(inn));
        command.ExecuteNonQuery();
        return (int)command.LastInsertedId;
    }

    public void UpdateSupplier(int id, string name, string? contactPerson, string? phone, string? email, string? inn)
    {
        _authorization.EnsureCanManageEquipment();
        ValidateName(name, "поставщика");
        Db.Execute(_connectionFactory, """
            UPDATE Suppliers
            SET supplier_name = @name, contact_person = @contactPerson,
                phone = @phone, email = @email, inn = @inn
            WHERE id_supplier = @id
            """,
            new[]
            {
                Db.P("@name", name.Trim()),
                Db.P("@contactPerson", NullIfEmpty(contactPerson)),
                Db.P("@phone", NullIfEmpty(phone)),
                Db.P("@email", NullIfEmpty(email)),
                Db.P("@inn", NullIfEmpty(inn)),
                Db.P("@id", id)
            });
    }

    public void DeleteSupplier(int id)
    {
        _authorization.EnsureCanManageEquipment();
        Db.Execute(_connectionFactory, "DELETE FROM Suppliers WHERE id_supplier = @id",
            new[] { Db.P("@id", id) });
    }

    public DataTable GetSoftwareTable() => Db.Query(_connectionFactory, """
        SELECT id_soft AS '_id',
               soft_name AS 'Программа',
               COALESCE(license_key, '') AS 'Лицензионный ключ',
               exp_date AS 'Действует до'
        FROM Software_Licenses
        ORDER BY soft_name
        """);

    public int AddSoftware(string name, string? licenseKey, DateTime? expirationDate)
    {
        _authorization.EnsureCanManageEquipment();
        ValidateName(name, "программы");

        using MySqlConnection connection = Db.Open(_connectionFactory);
        using MySqlCommand command = new("""
            INSERT INTO Software_Licenses (soft_name, license_key, exp_date)
            VALUES (@name, @licenseKey, @expirationDate)
            """, connection);
        command.Parameters.AddWithValue("@name", name.Trim());
        command.Parameters.AddWithValue("@licenseKey", NullIfEmpty(licenseKey));
        command.Parameters.AddWithValue("@expirationDate", expirationDate ?? (object)DBNull.Value);
        command.ExecuteNonQuery();
        return (int)command.LastInsertedId;
    }

    public void UpdateSoftware(int id, string name, string? licenseKey, DateTime? expirationDate)
    {
        _authorization.EnsureCanManageEquipment();
        ValidateName(name, "программы");
        Db.Execute(_connectionFactory, """
            UPDATE Software_Licenses
            SET soft_name = @name, license_key = @licenseKey, exp_date = @expirationDate
            WHERE id_soft = @id
            """,
            new[]
            {
                Db.P("@name", name.Trim()),
                Db.P("@licenseKey", NullIfEmpty(licenseKey)),
                Db.P("@expirationDate", expirationDate),
                Db.P("@id", id)
            });
    }

    public void DeleteSoftware(int id)
    {
        _authorization.EnsureCanManageEquipment();
        Db.Execute(_connectionFactory, "DELETE FROM Software_Licenses WHERE id_soft = @id",
            new[] { Db.P("@id", id) });
    }

    public DataTable GetInstalledSoftwareTable() => Db.Query(_connectionFactory, """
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

    public int AddInstalledSoftware(int equipmentId, int softwareId, DateTime? installDate)
    {
        _authorization.EnsureCanManageEquipment();

        using MySqlConnection connection = Db.Open(_connectionFactory);
        using MySqlCommand command = new("""
            INSERT INTO Installed_Software (id_equip, id_soft, install_date)
            VALUES (@equipmentId, @softwareId, @installDate)
            """, connection);
        command.Parameters.AddWithValue("@equipmentId", equipmentId);
        command.Parameters.AddWithValue("@softwareId", softwareId);
        command.Parameters.AddWithValue("@installDate", installDate ?? (object)DBNull.Value);
        command.ExecuteNonQuery();
        return (int)command.LastInsertedId;
    }

    public void DeleteInstalledSoftware(int id)
    {
        _authorization.EnsureCanManageEquipment();
        Db.Execute(_connectionFactory, "DELETE FROM Installed_Software WHERE id_install = @id",
            new[] { Db.P("@id", id) });
    }

    public DataTable GetMovementsTable() => Db.Query(_connectionFactory, """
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

    public int AddMovement(int equipmentId, int employeeId, int locationId, DateTime? moveDate,
        DateTime? returnDate)
    {
        _authorization.EnsureCanManageEquipment();
        ValidateDates(moveDate, returnDate);

        using MySqlConnection connection = Db.Open(_connectionFactory);
        using MySqlCommand command = new("""
            INSERT INTO Movement_Log (id_equip, id_emp, id_loc, move_date, return_date)
            VALUES (@equipmentId, @employeeId, @locationId, @moveDate, @returnDate)
            """, connection);
        command.Parameters.AddWithValue("@equipmentId", equipmentId);
        command.Parameters.AddWithValue("@employeeId", employeeId);
        command.Parameters.AddWithValue("@locationId", locationId);
        command.Parameters.AddWithValue("@moveDate", moveDate ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("@returnDate", returnDate ?? (object)DBNull.Value);
        command.ExecuteNonQuery();
        return (int)command.LastInsertedId;
    }

    public void UpdateMovement(int id, int equipmentId, int employeeId, int locationId,
        DateTime? moveDate, DateTime? returnDate)
    {
        _authorization.EnsureCanManageEquipment();
        ValidateDates(moveDate, returnDate);

        Db.Execute(_connectionFactory, """
            UPDATE Movement_Log
            SET id_equip = @equipmentId,
                id_emp = @employeeId,
                id_loc = @locationId,
                move_date = @moveDate,
                return_date = @returnDate
            WHERE id_move = @id
            """,
            new[]
            {
                Db.P("@equipmentId", equipmentId),
                Db.P("@employeeId", employeeId),
                Db.P("@locationId", locationId),
                Db.P("@moveDate", moveDate),
                Db.P("@returnDate", returnDate),
                Db.P("@id", id)
            });
    }

    public void DeleteMovement(int id)
    {
        _authorization.EnsureCanManageEquipment();
        Db.Execute(_connectionFactory, "DELETE FROM Movement_Log WHERE id_move = @id",
            new[] { Db.P("@id", id) });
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

    private static object NullIfEmpty(string? value) =>
        string.IsNullOrWhiteSpace(value) ? DBNull.Value : value.Trim();
}
