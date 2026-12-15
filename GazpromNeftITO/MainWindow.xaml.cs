using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using GazpromNeftITO.Logic;
using GazpromNeftITO.Pages;

namespace GazpromNeftITO;

public partial class MainWindow : Window
{
    private const uint SpiGetWorkArea = 0x0030;

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SystemParametersInfo(
        uint action, uint param, out NativeRect value, uint winIni);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr window);

    private readonly AppServices _services;
    private readonly List<(string Title, string Subtitle)> _history = new();

    public MainWindow()
    {
        InitializeComponent();
        _services = AppServices.Create();
        SourceInitialized += MainWindow_SourceInitialized;
        ShowLogin();
    }

    /// <summary>
    /// Окно не должно выходить за рабочую область экрана: при масштабировании
    /// 125–150 % окно 1280×820 DIP может оказаться больше монитора.
    /// </summary>
    private void MainWindow_SourceInitialized(object? sender, EventArgs e)
    {
        IntPtr handle = new WindowInteropHelper(this).Handle;
        uint dpi = GetDpiForWindow(handle);
        double scale = dpi > 0 ? dpi / 96.0 : 1.0;

        if (!SystemParametersInfo(SpiGetWorkArea, 0, out NativeRect workAreaPixels, 0))
            return;

        double availableWidth = (workAreaPixels.Right - workAreaPixels.Left) / scale;
        double availableHeight = (workAreaPixels.Bottom - workAreaPixels.Top) / scale;

        MinWidth = Math.Min(MinWidth, availableWidth);
        MinHeight = Math.Min(MinHeight, availableHeight);
        Width = Math.Min(Width, availableWidth);
        Height = Math.Min(Height, availableHeight);
    }

    public void ShowLogin()
    {
        Session.Logout();
        Sidebar.Visibility = Visibility.Collapsed;
        SidebarColumn.Width = new GridLength(0);
        HeaderBorder.Visibility = Visibility.Collapsed;

        UserNameText.Text = string.Empty;
        UserRoleText.Text = string.Empty;
        UserDepartmentText.Text = string.Empty;
        UserInitialsText.Text = string.Empty;
        RoleDescriptionText.Text = string.Empty;
        HeaderRoleText.Text = string.Empty;

        Title = "Газпромнефть ИТО — вход в систему";

        _history.Clear();
        while (MainFrame.CanGoBack)
            MainFrame.RemoveBackEntry();

        MainFrame.Navigate(new LoginPage(_services.AuthService, this));
    }

    public void ShowShell()
    {
        if (Session.CurrentUser is null)
        {
            ShowLogin();
            return;
        }

        Sidebar.Visibility = Visibility.Visible;
        SidebarColumn.Width = new GridLength(260);
        HeaderBorder.Visibility = Visibility.Visible;

        UserNameText.Text = Session.CurrentUser.FullName;
        UserRoleText.Text = Session.CurrentUser.PositionName;
        UserDepartmentText.Text = Session.CurrentUser.DepartmentName;
        UserInitialsText.Text = Session.CurrentUser.Initials;
        RoleDescriptionText.Text = _services.Authorization.RoleDescription;
        HeaderRoleText.Text = _services.Authorization.RoleTitle;

        Title = $"Газпромнефть ИТО — {Session.CurrentUser.FullName}";

        _history.Clear();
        OpenHomePage();

        // Страница входа не должна попадать в журнал навигации.
        while (MainFrame.CanGoBack)
            MainFrame.RemoveBackEntry();
    }

    public void OpenHomePage()
    {
        Navigate(new HomePage(_services), "Главная",
            "Сводка по оборудованию, ремонтам и сотрудникам");
    }

    public void OpenEquipmentPage()
    {
        Navigate(
            new EquipmentPage(_services.Equipment, _services.EquipmentDictionaries, _services.Authorization),
            "Оборудование",
            "Учёт техники, моделей, статусов, договоров, поставщиков, ПО и перемещений");
    }

    public void OpenRepairsPage()
    {
        Navigate(
            new RepairsPage(_services.Repairs, _services.Equipment, _services.Authorization),
            "Ремонты",
            "История неисправностей и стоимость ремонтных работ");
    }

    public void OpenEmployeesPage()
    {
        Navigate(
            new EmployeesPage(_services.Employees, _services.Authorization),
            "Сотрудники",
            "Штат компании, должности и права доступа");
    }

    public void OpenReferencesPage()
    {
        Navigate(
            new ReferencesPage(_services.References),
            "Все справочники",
            "Просмотр всех таблиц базы данных компании");
    }

    private void HomeButton_Click(object sender, RoutedEventArgs e) => OpenHomePage();

    private void EquipmentButton_Click(object sender, RoutedEventArgs e) => OpenEquipmentPage();

    private void RepairsButton_Click(object sender, RoutedEventArgs e) => OpenRepairsPage();

    private void EmployeesButton_Click(object sender, RoutedEventArgs e) => OpenEmployeesPage();

    private void ReferencesButton_Click(object sender, RoutedEventArgs e) => OpenReferencesPage();

    private void LogoutButton_Click(object sender, RoutedEventArgs e)
    {
        if (!Messages.Confirm("Выйти из системы?"))
            return;

        ShowLogin();
    }

    private void BackButton_Click(object sender, RoutedEventArgs e)
    {
        if (_history.Count > 1)
        {
            _history.RemoveAt(_history.Count - 1);
            (string title, string subtitle) = _history[^1];
            PageTitleText.Text = title;
            PageSubtitleText.Text = subtitle;

            if (MainFrame.CanGoBack)
                MainFrame.GoBack();
            else
                OpenHomePage();

            return;
        }

        OpenHomePage();
    }

    private void Navigate(Page page, string title, string subtitle)
    {
        _history.Add((title, subtitle));
        PageTitleText.Text = title;
        PageSubtitleText.Text = subtitle;
        MainFrame.Navigate(page);
    }
}
