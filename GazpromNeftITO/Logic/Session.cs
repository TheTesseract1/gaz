using GazpromNeftITO.Models;

namespace GazpromNeftITO.Logic;

/// <summary>
/// Текущий авторизованный пользователь. Регистрация в приложении не предусмотрена:
/// сотрудник уже существует в базе данных.
/// </summary>
public static class Session
{
    public static Employee? CurrentUser { get; private set; }

    public static bool IsAuthenticated => CurrentUser is not null;

    public static void Login(Employee employee)
    {
        CurrentUser = employee;
    }

    public static void Logout()
    {
        CurrentUser = null;
    }
}
