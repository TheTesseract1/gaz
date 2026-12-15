using GazpromNeftITO.Logic;
using GazpromNeftITO.Models;
using MySqlConnector;

namespace GazpromNeftITO.Data;

/// <summary>
/// История ремонтов. Изменять ремонты может только техник-электрик.
/// </summary>
public interface IRepairService
{
    List<RepairItem> GetAll(string? search = null);
    List<LookupItem> GetEquipmentLookup();
    int Add(RepairEditModel repair);
    void Update(int id, RepairEditModel repair);
    void Delete(int id);
    void SetEquipmentStatus(int equipmentId, string statusName);
}

public sealed class RepairService : IRepairService
{
    private readonly IConnectionFactory _connectionFactory;
    private readonly IAuthorizationService _authorization;

    public RepairService(IConnectionFactory connectionFactory, IAuthorizationService authorization)
    {
        _connectionFactory = connectionFactory;
        _authorization = authorization;
    }

    public List<RepairItem> GetAll(string? search = null)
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

        MySqlParameter? searchParameter = null;
        if (!string.IsNullOrWhiteSpace(search))
        {
            sql += """
                 WHERE e.inv_num LIKE @search
                    OR mo.model_name LIKE @search
                    OR ma.manuf_name LIKE @search
                    OR rh.fault_description LIKE @search
                """;
            searchParameter = Db.P("@search", $"%{search.Trim()}%");
        }

        sql += " ORDER BY rh.repair_date DESC, rh.id_repair DESC";

        List<RepairItem> repairs = new();
        using MySqlConnection connection = Db.Open(_connectionFactory);
        using MySqlCommand command = new(sql, connection);
        if (searchParameter is not null)
            command.Parameters.Add(searchParameter);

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

    public List<LookupItem> GetEquipmentLookup() =>
        Db.Lookup(_connectionFactory, """
            SELECT e.id_equip, CONCAT(e.inv_num, ' — ', ma.manuf_name, ' ', mo.model_name)
            FROM Equipment e
            JOIN Models mo ON mo.id_model = e.id_model
            JOIN Manufacturers ma ON ma.id_manuf = mo.id_manuf
            ORDER BY e.inv_num
            """);

    public int Add(RepairEditModel repair)
    {
        _authorization.EnsureCanManageRepairs();
        Validate(repair);

        using MySqlConnection connection = Db.Open(_connectionFactory);
        using MySqlCommand command = new("""
            INSERT INTO Repair_History (id_equip, fault_description, repair_cost, repair_date)
            VALUES (@equipmentId, @faultDescription, @repairCost, @repairDate)
            """, connection);
        AddParameters(command, repair);
        command.ExecuteNonQuery();
        return (int)command.LastInsertedId;
    }

    public void Update(int id, RepairEditModel repair)
    {
        _authorization.EnsureCanManageRepairs();
        Validate(repair);

        Db.Execute(_connectionFactory, """
            UPDATE Repair_History
            SET id_equip = @equipmentId,
                fault_description = @faultDescription,
                repair_cost = @repairCost,
                repair_date = @repairDate
            WHERE id_repair = @id
            """,
            new[]
            {
                Db.P("@equipmentId", repair.EquipmentId),
                Db.P("@faultDescription", repair.FaultDescription),
                Db.P("@repairCost", repair.RepairCost),
                Db.P("@repairDate", repair.RepairDate),
                Db.P("@id", id)
            });
    }

    public void Delete(int id)
    {
        _authorization.EnsureCanManageRepairs();
        Db.Execute(_connectionFactory, "DELETE FROM Repair_History WHERE id_repair = @id",
            new[] { Db.P("@id", id) });
    }

    public void SetEquipmentStatus(int equipmentId, string statusName)
    {
        _authorization.EnsureCanManageRepairs();

        object? statusId = Db.Scalar(_connectionFactory,
            "SELECT id_status FROM Statuses WHERE status_name = @name LIMIT 1",
            new[] { Db.P("@name", statusName) });

        if (statusId is null || statusId == DBNull.Value)
            throw new InvalidOperationException($"Статус «{statusName}» не найден в справочнике.");

        Db.Execute(_connectionFactory, "UPDATE Equipment SET id_status = @statusId WHERE id_equip = @id",
            new[] { Db.P("@statusId", Convert.ToInt32(statusId)), Db.P("@id", equipmentId) });
    }

    private static void Validate(RepairEditModel repair)
    {
        if (repair.EquipmentId <= 0)
            throw new InvalidOperationException("Выберите оборудование.");
        if (string.IsNullOrWhiteSpace(repair.FaultDescription))
            throw new InvalidOperationException("Опишите неисправность.");
        if (repair.RepairCost is < 0)
            throw new InvalidOperationException("Стоимость ремонта не может быть отрицательной.");
    }

    private static void AddParameters(MySqlCommand command, RepairEditModel repair)
    {
        command.Parameters.AddWithValue("@equipmentId", repair.EquipmentId);
        command.Parameters.AddWithValue("@faultDescription",
            string.IsNullOrWhiteSpace(repair.FaultDescription) ? DBNull.Value : repair.FaultDescription.Trim());
        command.Parameters.AddWithValue("@repairCost", repair.RepairCost ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("@repairDate", repair.RepairDate ?? (object)DBNull.Value);
    }
}
