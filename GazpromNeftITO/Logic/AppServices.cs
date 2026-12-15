using GazpromNeftITO.Data;

namespace GazpromNeftITO.Logic;

/// <summary>
/// Точка сборки зависимостей приложения. Все страницы получают сервисы
/// через конструктор, а не создают их самостоятельно (инверсия зависимостей).
/// </summary>
public sealed class AppServices
{
    public IConnectionFactory ConnectionFactory { get; }
    public IAuthorizationService Authorization { get; }
    public IAuthService AuthService { get; }
    public IEmployeeService Employees { get; }
    public IEquipmentService Equipment { get; }
    public IEquipmentDictionaryService EquipmentDictionaries { get; }
    public IRepairService Repairs { get; }
    public IReferenceService References { get; }

    private AppServices()
    {
        ConnectionFactory = new MySqlConnectionFactory();
        Authorization = new AuthorizationService();
        AuthService = new AuthService(ConnectionFactory);
        Employees = new EmployeeService(ConnectionFactory, Authorization);
        Equipment = new EquipmentService(ConnectionFactory, Authorization);
        EquipmentDictionaries = new EquipmentDictionaryService(ConnectionFactory, Authorization);
        Repairs = new RepairService(ConnectionFactory, Authorization);
        References = new ReferenceService(ConnectionFactory);
    }

    public static AppServices Create() => new();
}
