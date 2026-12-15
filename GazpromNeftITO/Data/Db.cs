using System.Data;
using GazpromNeftITO.Models;
using MySqlConnector;

namespace GazpromNeftITO.Data;

/// <summary>
/// Небольшой помощник для выполнения однотипных SQL-команд.
/// </summary>
internal static class Db
{
    /// <summary>
    /// Открывает подключение и при сбое сети повторяет попытку. Удалённый сервер
    /// иногда отвечает не сразу — три попытки заметно повышают устойчивость.
    /// </summary>
    public static MySqlConnection Open(IConnectionFactory factory)
    {
        const int attempts = 3;
        MySqlException? lastError = null;

        for (int attempt = 1; attempt <= attempts; attempt++)
        {
            MySqlConnection connection = factory.Create();
            try
            {
                connection.Open();
                return connection;
            }
            catch (MySqlException exception)
            {
                connection.Dispose();
                lastError = exception;

                if (attempt < attempts)
                    Thread.Sleep(400 * attempt);
            }
        }

        throw lastError!;
    }

    public static DataTable Query(IConnectionFactory factory, string sql,
        IReadOnlyList<MySqlParameter>? parameters = null)
    {
        using MySqlConnection connection = Open(factory);
        using MySqlCommand command = new(sql, connection);
        AddParameters(command, parameters);

        using MySqlDataAdapter adapter = new(command);
        DataTable table = new();
        adapter.Fill(table);
        return table;
    }

    public static int Execute(IConnectionFactory factory, string sql,
        IReadOnlyList<MySqlParameter>? parameters = null)
    {
        using MySqlConnection connection = Open(factory);
        using MySqlCommand command = new(sql, connection);
        AddParameters(command, parameters);
        return command.ExecuteNonQuery();
    }

    public static object? Scalar(IConnectionFactory factory, string sql,
        IReadOnlyList<MySqlParameter>? parameters = null)
    {
        using MySqlConnection connection = Open(factory);
        using MySqlCommand command = new(sql, connection);
        AddParameters(command, parameters);
        return command.ExecuteScalar();
    }

    public static List<LookupItem> Lookup(IConnectionFactory factory, string sql)
    {
        List<LookupItem> result = new();
        using MySqlConnection connection = Open(factory);
        using MySqlCommand command = new(sql, connection);
        using MySqlDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new LookupItem
            {
                Id = Convert.ToInt32(reader[0]),
                Name = reader.IsDBNull(1) ? string.Empty : Convert.ToString(reader[1]) ?? string.Empty
            });
        }
        return result;
    }

    public static MySqlParameter P(string name, object? value) =>
        new(name, value ?? DBNull.Value);

    private static void AddParameters(MySqlCommand command, IReadOnlyList<MySqlParameter>? parameters)
    {
        if (parameters is null)
            return;

        foreach (MySqlParameter parameter in parameters)
            command.Parameters.Add(parameter);
    }
}
