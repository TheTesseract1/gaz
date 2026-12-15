using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using GazpromNeftITO.Data;
using GazpromNeftITO.Logic;
using GazpromNeftITO.Models;

namespace GazpromNeftITO.Pages;

public partial class LoginPage : Page
{
    private readonly IAuthService _authService;
    private readonly MainWindow _shell;

    public LoginPage(IAuthService authService, MainWindow shell)
    {
        InitializeComponent();
        _authService = authService;
        _shell = shell;
    }

    private void Page_Loaded(object sender, RoutedEventArgs e)
    {
        EmailTextBox.Focus();
    }

    private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            TryLogin();
    }

    private void LoginButton_Click(object sender, RoutedEventArgs e) => TryLogin();

    private async void TryLogin()
    {
        if (!LoginButton.IsEnabled)
            return;

        string email = EmailTextBox.Text.Trim();
        string password = PasswordBox.Password;

        if (email.Length == 0)
        {
            Messages.ShowWarning("Введите корпоративную электронную почту.");
            EmailTextBox.Focus();
            return;
        }

        if (password.Length == 0)
        {
            Messages.ShowWarning("Введите пароль.");
            PasswordBox.Focus();
            return;
        }

        LoginButton.IsEnabled = false;
        LoginButton.Content = "Проверка данных…";

        try
        {
            Employee? employee = await Task.Run(() => _authService.Authenticate(email, password));
            if (employee is null)
            {
                Messages.ShowWarning(
                    "Неверная электронная почта или пароль.\n\n" +
                    "Проверьте данные и повторите попытку. Регистрация в системе не требуется.");
                PasswordBox.Clear();
                PasswordBox.Focus();
                return;
            }

            Session.Login(employee);
            _shell.ShowShell();
        }
        catch (Exception exception)
        {
            Messages.ShowDatabaseError(exception);
        }
        finally
        {
            LoginButton.Content = "Войти";
            LoginButton.IsEnabled = true;
        }
    }
}
