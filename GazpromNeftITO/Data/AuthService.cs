using GazpromNeftITO.Models;
using MySqlConnector;

namespace GazpromNeftITO.Data;

/// <summary>
/// Авторизация по данным, которые уже хранятся в таблице Employees.
/// </summary>
public interface IAuthService
{
    Employee? Authenticate(string email, string password);
}

public sealed class AuthService : IAuthService
{
    private const string Sql = """
        SELECT e.id_emp, e.first_name, e.last_name, e.patronymic,
               e.id_dept, e.id_pos, e.phone, e.email, e.password,
               d.dept_name, p.pos_name
        FROM Employees e
        JOIN Departments d ON d.id_dept = e.id_dept
        JOIN Positions p ON p.id_pos = e.id_pos
        WHERE e.email = @email AND e.password = @password
        LIMIT 1
        """;

    private readonly IConnectionFactory _connectionFactory;

    public AuthService(IConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public Employee? Authenticate(string email, string password)
    {
        using MySqlConnection connection = Db.Open(_connectionFactory);
        using MySqlCommand command = new(Sql, connection);
        command.Parameters.AddWithValue("@email", email.Trim());
        command.Parameters.AddWithValue("@password", password);

        using MySqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
            return null;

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
}
