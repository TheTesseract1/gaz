using MySqlConnector;

namespace GazpromNeftITO.Data;

/// <summary>
/// Абстракция над созданием подключения. Позволяет заменить источник данных
/// без изменения сервисов и страниц приложения.
/// </summary>
public interface IConnectionFactory
{
    MySqlConnection Create();
}

/// <summary>
/// Фабрика подключений к MySQL. Строка подключения задана в одном месте.
/// </summary>
public sealed class MySqlConnectionFactory : IConnectionFactory
{
    private const string ConnectionString =
        "Server=88.218.168.195; Port=3306; Database=isp-41_kaydash_av_DATA_BASE; " +
        "UserId=isp-41_kaydash_av; Password=isp-41_kaydash_av; CharSet=utf8mb4; " +
        "Connection Timeout=15";

    public MySqlConnection Create() => new(ConnectionString);
}

/// <summary>
/// Совместимый со стилем методички класс подключения к базе данных.
/// </summary>
public static class Database
{
    public const string ConnectionString =
        "Server=88.218.168.195; Port=3306; Database=isp-41_kaydash_av_DATA_BASE; " +
        "UserId=isp-41_kaydash_av; Password=isp-41_kaydash_av; CharSet=utf8mb4; " +
        "Connection Timeout=15";

    public static MySqlConnection OpenConnection()
    {
        MySqlConnection connection = new(ConnectionString);
        connection.Open();
        return connection;
    }
}

