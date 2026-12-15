using System.Windows;

namespace GazpromNeftITO.Logic;

/// <summary>
/// Единый набор окон сообщений: информация, предупреждение, ошибка, подтверждение.
/// </summary>
public static class Messages
{
    private const string Title = "Газпромнефть ИТО";

    public static void ShowInfo(string text) =>
        MessageBox.Show(text, Title, MessageBoxButton.OK, MessageBoxImage.Information);

    public static void ShowWarning(string text) =>
        MessageBox.Show(text, Title, MessageBoxButton.OK, MessageBoxImage.Warning);

    public static void ShowError(string text) =>
        MessageBox.Show(text, Title, MessageBoxButton.OK, MessageBoxImage.Error);

    public static bool Confirm(string text) =>
        MessageBox.Show(text, Title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    public static void ShowDatabaseError(Exception exception)
    {
        MessageBox.Show(
            "Не удалось выполнить операцию с базой данных.\n\n" +
            "Проверьте подключение к серверу и повторите попытку.\n\n" +
            $"Техническая информация: {exception.Message}",
            Title,
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }
}
