using System.Windows;
using System.Windows.Controls;
using GazpromNeftITO.Logic;
using GazpromNeftITO.Models;

namespace GazpromNeftITO.Pages;

public partial class HomePage : Page
{
    private readonly AppServices _services;

    public HomePage(AppServices services)
    {
        InitializeComponent();
        _services = services;
    }

    private void Page_Loaded(object sender, RoutedEventArgs e)
    {
        Employee? user = Session.CurrentUser;
        GreetingText.Text = user is null
            ? "Добро пожаловать"
            : $"Добрый день, {user.FirstName}!";
        RoleText.Text = user is null
            ? string.Empty
            : $"{user.PositionName} · {user.DepartmentName}";

        RightsText.Text = _services.Authorization.RoleDescription;

        try
        {
            EquipmentCountText.Text = _services.Equipment.GetAll().Count.ToString();
            RepairsCountText.Text = _services.Repairs.GetAll().Count.ToString();
            EmployeesCountText.Text = _services.Employees.GetAll().Count.ToString();
            SoftwareCountText.Text = _services.References
                .GetTable(ReferenceTable.SoftwareLicenses).Rows.Count.ToString();

            RecentRepairsGrid.ItemsSource = _services.Repairs.GetAll()
                .Take(5)
                .ToList();
        }
        catch (Exception exception)
        {
            Messages.ShowDatabaseError(exception);
        }
    }

    private void EquipmentButton_Click(object sender, RoutedEventArgs e) =>
        (Window.GetWindow(this) as MainWindow)?.OpenEquipmentPage();

    private void RepairsButton_Click(object sender, RoutedEventArgs e) =>
        (Window.GetWindow(this) as MainWindow)?.OpenRepairsPage();

    private void EmployeesButton_Click(object sender, RoutedEventArgs e) =>
        (Window.GetWindow(this) as MainWindow)?.OpenEmployeesPage();

    private void ReferencesButton_Click(object sender, RoutedEventArgs e) =>
        (Window.GetWindow(this) as MainWindow)?.OpenReferencesPage();
}
