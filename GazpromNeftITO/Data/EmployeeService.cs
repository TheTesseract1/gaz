using GazpromNeftITO.Logic;
using GazpromNeftITO.Models;
using MySqlConnector;

namespace GazpromNeftITO.Data;

/// <summary>
/// Просмотр и управление сотрудниками. Изменять сотрудников может только
/// начальник отдела.
/// </summary>
public interface IEmployeeService
{
    List<Employee> GetAll(string? search = null);
    List<LookupItem> GetDepartments();
    List<LookupItem> GetPositions();
    bool EmailExists(string email, int? excludeEmployeeId = null);
    int Add(Employee employee);
    void Update(Employee employee, string? newPassword = null);
    void Delete(int employeeId);
}

public sealed class EmployeeService : IEmployeeService
{
    private const string SelectSql = """
        SELECT e.id_emp, e.first_name, e.last_name, e.patronymic,
               e.id_dept, e.id_pos, e.phone, e.email, e.password,
               d.dept_name, p.pos_name
        FROM Employees e
        JOIN Departments d ON d.id_dept = e.id_dept
        JOIN Positions p ON p.id_pos = e.id_pos
        """;

    private readonly IConnectionFactory _connectionFactory;
    private readonly IAuthorizationService _authorization;

    public EmployeeService(IConnectionFactory connectionFactory, IAuthorizationService authorization)
    {
        _connectionFactory = connectionFactory;
        _authorization = authorization;
    }

    public List<Employee> GetAll(string? search = null)
    {
        string sql = SelectSql;
        List<MySqlParameter> parameters = new();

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
            parameters.Add(Db.P("@search", $"%{search.Trim()}%"));
        }

        sql += " ORDER BY e.last_name, e.first_name, e.patronymic";

        List<Employee> employees = new();
        using MySqlConnection connection = Db.Open(_connectionFactory);
        using MySqlCommand command = new(sql, connection);
        foreach (MySqlParameter parameter in parameters)
            command.Parameters.Add(parameter);

        using MySqlDataReader reader = command.ExecuteReader();
        while (reader.Read())
            employees.Add(ReadEmployee(reader));

        return employees;
    }

    public List<LookupItem> GetDepartments() =>
        Db.Lookup(_connectionFactory, "SELECT id_dept, dept_name FROM Departments ORDER BY dept_name");

    public List<LookupItem> GetPositions() =>
        Db.Lookup(_connectionFactory, "SELECT id_pos, pos_name FROM Positions ORDER BY pos_name");

    public bool EmailExists(string email, int? excludeEmployeeId = null)
    {
        const string sql = """
            SELECT COUNT(*)
            FROM Employees
            WHERE LOWER(email) = LOWER(@email)
              AND (@excludeId IS NULL OR id_emp <> @excludeId)
            """;

        object? result = Db.Scalar(_connectionFactory, sql,
            new[]
            {
                Db.P("@email", email.Trim()),
                Db.P("@excludeId", excludeEmployeeId)
            });

        return Convert.ToInt32(result) > 0;
    }

    public int Add(Employee employee)
    {
        _authorization.EnsureCanManageEmployees();
        Validate(employee, requirePassword: true);

        if (EmailExists(employee.Email))
            throw new InvalidOperationException("Сотрудник с такой электронной почтой уже существует.");

        const string sql = """
            INSERT INTO Employees
                (first_name, last_name, patronymic, id_dept, id_pos, phone, email, password)
            VALUES
                (@firstName, @lastName, @patronymic, @departmentId, @positionId, @phone, @email, @password)
            """;

        using MySqlConnection connection = Db.Open(_connectionFactory);
        using MySqlCommand command = new(sql, connection);
        AddEmployeeParameters(command, employee);
        command.Parameters.AddWithValue("@password", employee.Password);
        command.ExecuteNonQuery();
        return (int)command.LastInsertedId;
    }

    public void Update(Employee employee, string? newPassword = null)
    {
        _authorization.EnsureCanManageEmployees();
        Validate(employee, requirePassword: false);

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

        using MySqlConnection connection = Db.Open(_connectionFactory);
        using MySqlCommand command = new(sql, connection);
        AddEmployeeParameters(command, employee);
        command.Parameters.AddWithValue("@id", employee.Id);
        if (!string.IsNullOrWhiteSpace(newPassword))
            command.Parameters.AddWithValue("@password", newPassword);
        command.ExecuteNonQuery();
    }

    public void Delete(int employeeId)
    {
        _authorization.EnsureCanManageEmployees();

        if (Session.CurrentUser?.Id == employeeId)
            throw new InvalidOperationException("Нельзя удалить собственную учётную запись.");

        const string sql = "DELETE FROM Employees WHERE id_emp = @id";
        Db.Execute(_connectionFactory, sql, new[] { Db.P("@id", employeeId) });
    }

    private static void Validate(Employee employee, bool requirePassword)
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

    private static Employee ReadEmployee(MySqlDataReader reader) => new()
    {
        Id = reader.GetInt32("id_emp"),
        FirstName = reader.GetString("first_name"),
        LastName = reader.GetString("last_name"),
        Patronymic = reader.GetString("patronymic"),
        DepartmentId = reader.GetInt32("id_dept"),
        PositionId = reader.GetInt32("id_pos"),
        Phone = reader.IsDBNull(reader.GetOrdinal("phone")) ? null : reader.GetString("phone"),
        Email = reader.GetString("email"),
        Password = reader.GetString("password"),
        DepartmentName = reader.GetString("dept_name"),
        PositionName = reader.GetString("pos_name")
    };
}
