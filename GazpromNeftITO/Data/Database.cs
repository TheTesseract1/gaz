using MySqlConnector;

namespace GazpromNeftITO.Data;

/// <summary>
/// Подключение к базе данных MySQL.
/// Строка подключения хранится в одном месте — как в методичке.
/// </summary>
public static class Database
{
    private const string ConnectionString =
        "Server=88.218.168.195; Port=3306; Database=isp-41_kaydash_av_DATA_BASE; " +
        "UserId=isp-41_kaydash_av; Password=isp-41_kaydash_av; CharSet=utf8mb4; " +
        "Connection Timeout=15";

    /// <summary>
    /// Открывает новое подключение к базе данных.
    /// </summary>
    public static MySqlConnection OpenConnection()
    {
        MySqlConnection connection = new MySqlConnection(ConnectionString);
        connection.Open();
        return connection;
    }
}
