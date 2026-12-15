using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using GazpromNeftITO.Data;
using GazpromNeftITO.Logic;
using GazpromNeftITO.Models;
using GazpromNeftITO.Windows;

namespace GazpromNeftITO.Pages;

public partial class EmployeesPage : Page
{
    private readonly IEmployeeService _employeeService;
    private readonly IAuthorizationService _authorization;
    private bool _loaded;

    public EmployeesPage(IEmployeeService employeeService, IAuthorizationService authorization)
    {
        InitializeComponent();
        _employeeService = employeeService;
        _authorization = authorization;
    }

    private void Page_Loaded(object sender, RoutedEventArgs e)
    {
        bool canManage = _authorization.CanManageEmployees;
        AddButton.IsEnabled = canManage;
        EditButton.IsEnabled = canManage;
        DeleteButton.IsEnabled = canManage;
        ReadOnlyBanner.Visibility = canManage ? Visibility.Collapsed : Visibility.Visible;

        try
        {
            List<LookupItem> departments = new() { new LookupItem { Id = 0, Name = "Все отделы" } };
            departments.AddRange(_employeeService.GetDepartments());
            DepartmentFilterComboBox.ItemsSource = departments;
            DepartmentFilterComboBox.SelectedValue = 0;
        }
        catch (Exception exception)
        {
            Messages.ShowDatabaseError(exception);
        }

        _loaded = true;
        LoadEmployees();
    }

    private void LoadEmployees()
    {
        if (!_loaded)
            return;

        try
        {
            List<Employee> employees = _employeeService.GetAll(SearchTextBox.Text);

            if (DepartmentFilterComboBox.SelectedValue is int departmentId && departmentId > 0)
                employees = employees.Where(item => item.DepartmentId == departmentId).ToList();

            string sortKey = (SortComboBox.SelectedItem as ComboBoxItem)?.Tag as string ?? "name";
            employees = SortEmployees(employees, sortKey);

            EmployeesGrid.ItemsSource = employees;
            CountText.Text = $"Найдено: {employees.Count}";
        }
        catch (Exception exception)
        {
            Messages.ShowDatabaseError(exception);
        }
    }

    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e) => LoadEmployees();

    private void Filter_Changed(object sender, SelectionChangedEventArgs e) => LoadEmployees();

    private void ResetFiltersButton_Click(object sender, RoutedEventArgs e)
    {
        SearchTextBox.Text = string.Empty;
        DepartmentFilterComboBox.SelectedValue = 0;
        SortComboBox.SelectedIndex = 0;
        LoadEmployees();
    }

    private static List<Employee> SortEmployees(List<Employee> employees, string key)
    {
        StringComparer comparer = StringComparer.CurrentCultureIgnoreCase;

        return key switch
        {
            "position" => employees
                .OrderBy(item => item.PositionName, comparer)
                .ThenBy(item => item.LastName, comparer)
                .ThenBy(item => item.FirstName, comparer)
                .ToList(),
            "department" => employees
                .OrderBy(item => item.DepartmentName, comparer)
                .ThenBy(item => item.LastName, comparer)
                .ThenBy(item => item.FirstName, comparer)
                .ToList(),
            _ => employees
                .OrderBy(item => item.LastName, comparer)
                .ThenBy(item => item.FirstName, comparer)
                .ThenBy(item => item.Patronymic, comparer)
                .ToList()
        };
    }

    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_authorization.CanManageEmployees)
            return;

        try
        {
            List<LookupItem> departments = _employeeService.GetDepartments();
            List<LookupItem> positions = _employeeService.GetPositions();

            EntityEditWindow dialog = new(
                "Новый сотрудник",
                "Укажите данные сотрудника. Почта будет использоваться как логин, пароль хранится в базе данных.",
                new[]
                {
                    EditField.Text("lastName", "Фамилия"),
                    EditField.Text("firstName", "Имя"),
                    EditField.Text("patronymic", "Отчество", required: false,
                        hint: "Можно оставить пустым, если отчества нет."),
                    EditField.Text("email", "Электронная почта (логин)"),
                    EditField.Text("phone", "Телефон", required: false),
                    EditField.Choice("departmentId", "Отдел", departments),
                    EditField.Choice("positionId", "Должность", positions),
                    EditField.Password("password", "Пароль")
                });

            if (dialog.ShowDialog() != true)
                return;

            Employee employee = new()
            {
                LastName = GetString(dialog.Values, "lastName"),
                FirstName = GetString(dialog.Values, "firstName"),
                Patronymic = GetString(dialog.Values, "patronymic"),
                Email = GetString(dialog.Values, "email"),
                Phone = GetString(dialog.Values, "phone"),
                DepartmentId = GetInt(dialog.Values, "departmentId"),
                PositionId = GetInt(dialog.Values, "positionId"),
                Password = GetString(dialog.Values, "password")
            };

            _employeeService.Add(employee);
            Messages.ShowInfo("Сотрудник добавлен. Теперь он может войти в систему по своей почте и паролю.");
            LoadEmployees();
        }
        catch (InvalidOperationException exception)
        {
            Messages.ShowWarning(exception.Message);
        }
        catch (UnauthorizedAccessException exception)
        {
            Messages.ShowWarning(exception.Message);
        }
        catch (Exception exception)
        {
            Messages.ShowDatabaseError(exception);
        }
    }

    private void EditButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_authorization.CanManageEmployees)
            return;

        if (EmployeesGrid.SelectedItem is not Employee employee)
        {
            Messages.ShowWarning("Сначала выберите сотрудника в списке.");
            return;
        }

        try
        {
            List<LookupItem> departments = _employeeService.GetDepartments();
            List<LookupItem> positions = _employeeService.GetPositions();

            Dictionary<string, object?> initial = new()
            {
                ["lastName"] = employee.LastName,
                ["firstName"] = employee.FirstName,
                ["patronymic"] = employee.Patronymic,
                ["email"] = employee.Email,
                ["phone"] = employee.Phone,
                ["departmentId"] = employee.DepartmentId,
                ["positionId"] = employee.PositionId
            };

            EntityEditWindow dialog = new(
                $"Сотрудник: {employee.FullName}",
                "Измените данные сотрудника. Пароль можно оставить пустым — тогда он не изменится.",
                new[]
                {
                    EditField.Text("lastName", "Фамилия"),
                    EditField.Text("firstName", "Имя"),
                    EditField.Text("patronymic", "Отчество", required: false),
                    EditField.Text("email", "Электронная почта (логин)"),
                    EditField.Text("phone", "Телефон", required: false),
                    EditField.Choice("departmentId", "Отдел", departments),
                    EditField.Choice("positionId", "Должность", positions),
                    EditField.Password("password", "Новый пароль", required: false,
                        hint: "Оставьте пустым, чтобы сохранить текущий пароль.")
                },
                initial);

            if (dialog.ShowDialog() != true)
                return;

            employee.LastName = GetString(dialog.Values, "lastName");
            employee.FirstName = GetString(dialog.Values, "firstName");
            employee.Patronymic = GetString(dialog.Values, "patronymic");
            employee.Email = GetString(dialog.Values, "email");
            employee.Phone = GetString(dialog.Values, "phone");
            employee.DepartmentId = GetInt(dialog.Values, "departmentId");
            employee.PositionId = GetInt(dialog.Values, "positionId");

            string newPassword = GetString(dialog.Values, "password");
            _employeeService.Update(employee, string.IsNullOrWhiteSpace(newPassword) ? null : newPassword);
            Messages.ShowInfo("Данные сотрудника сохранены.");
            LoadEmployees();
        }
        catch (InvalidOperationException exception)
        {
            Messages.ShowWarning(exception.Message);
        }
        catch (UnauthorizedAccessException exception)
        {
            Messages.ShowWarning(exception.Message);
        }
        catch (Exception exception)
        {
            Messages.ShowDatabaseError(exception);
        }
    }

    private void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_authorization.CanManageEmployees)
            return;

        if (EmployeesGrid.SelectedItem is not Employee employee)
        {
            Messages.ShowWarning("Сначала выберите сотрудника в списке.");
            return;
        }

        if (!Messages.Confirm($"Удалить сотрудника «{employee.FullName}»?\n\n" +
                              "Если сотрудник указан в журнале перемещений, удаление будет запрещено."))
            return;

        try
        {
            _employeeService.Delete(employee.Id);
            Messages.ShowInfo("Сотрудник удалён.");
            LoadEmployees();
        }
        catch (InvalidOperationException exception)
        {
            Messages.ShowWarning(exception.Message);
        }
        catch (UnauthorizedAccessException exception)
        {
            Messages.ShowWarning(exception.Message);
        }
        catch (Exception exception)
        {
            Messages.ShowDatabaseError(exception);
        }
    }

    private void EmployeesGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (_authorization.CanManageEmployees && EmployeesGrid.SelectedItem is Employee)
            EditButton_Click(sender, e);
    }

    private static string GetString(IReadOnlyDictionary<string, object?> values, string key) =>
        values.TryGetValue(key, out object? value) ? Convert.ToString(value) ?? string.Empty : string.Empty;

    private static int GetInt(IReadOnlyDictionary<string, object?> values, string key) =>
        values.TryGetValue(key, out object? value) && value is not null ? Convert.ToInt32(value) : 0;
}
