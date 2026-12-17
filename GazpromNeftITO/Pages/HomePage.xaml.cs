using System.Windows;
using System.Windows.Controls;
using GazpromNeftITO.Data;
using GazpromNeftITO.Logic;
using GazpromNeftITO.Models;

namespace GazpromNeftITO.Pages;

public partial class HomePage : Page
{
    public HomePage()
    {
        InitializeComponent();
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

        RightsText.Text = Access.RoleDescription;

        try
        {
            EquipmentCountText.Text = DataService.GetEquipment().Count.ToString();
            RepairsCountText.Text = DataService.GetRepairs().Count.ToString();
            EmployeesCountText.Text = DataService.GetEmployees().Count.ToString();
            SoftwareCountText.Text = DataService
                .GetReferenceTable(ReferenceTable.SoftwareLicenses).Rows.Count.ToString();

            RecentRepairsGrid.ItemsSource = DataService.GetRepairs()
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
