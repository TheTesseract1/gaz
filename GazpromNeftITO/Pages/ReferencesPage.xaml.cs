using System.Data;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using GazpromNeftITO.Data;
using GazpromNeftITO.Logic;
using GazpromNeftITO.Models;

namespace GazpromNeftITO.Pages;

public partial class ReferencesPage : Page
{
    private readonly IReferenceService _referenceService;
    private readonly Dictionary<TabItem, DataTable> _tables = new();
    private bool _loaded;

    public ReferencesPage(IReferenceService referenceService)
    {
        InitializeComponent();
        _referenceService = referenceService;
    }

    private void Page_Loaded(object sender, RoutedEventArgs e)
    {
        if (_loaded)
            return;
        _loaded = true;
        BuildTabs();
    }

    private void BuildTabs()
    {
        TablesTabControl.Items.Clear();
        _tables.Clear();

        try
        {
            foreach (ReferenceTableInfo info in _referenceService.GetTables())
            {
                DataTable table = _referenceService.GetTable(info.Table);

                DataGrid grid = new()
                {
                    ItemsSource = table.DefaultView,
                    AutoGenerateColumns = true,
                    Tag = table,
                    Margin = new Thickness(0, 8, 0, 8)
                };
                grid.AutoGeneratingColumn += DataGrid_AutoGeneratingColumn;

                TextBlock description = new()
                {
                    Text = info.Description,
                    Style = (Style)FindResource("MutedText"),
                    Margin = new Thickness(2, 8, 0, 4)
                };

                TextBlock count = new()
                {
                    Text = $"Записей: {table.Rows.Count}",
                    Style = (Style)FindResource("MutedText")
                };

                Grid content = new();
                content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                content.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                Grid.SetRow(description, 0);
                Grid.SetRow(grid, 1);
                Grid.SetRow(count, 2);
                content.Children.Add(description);
                content.Children.Add(grid);
                content.Children.Add(count);

                TabItem tab = new()
                {
                    Header = info.Title,
                    Content = content,
                    Tag = info
                };

                _tables[tab] = table;
                TablesTabControl.Items.Add(tab);
            }

            if (TablesTabControl.Items.Count > 0)
                TablesTabControl.SelectedIndex = 0;
        }
        catch (Exception exception)
        {
            Messages.ShowDatabaseError(exception);
        }
    }

    private static void DataGrid_AutoGeneratingColumn(object? sender, DataGridAutoGeneratingColumnEventArgs e)
    {
        if (e.PropertyName.StartsWith('_'))
            e.Cancel = true;
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e) => BuildTabs();

    private void ExportButton_Click(object sender, RoutedEventArgs e)
    {
        if (TablesTabControl.SelectedItem is not TabItem selectedTab ||
            !_tables.TryGetValue(selectedTab, out DataTable? table))
        {
            Messages.ShowWarning("Выберите таблицу для экспорта.");
            return;
        }

        string title = selectedTab.Header?.ToString() ?? "Справочник";
        SaveFileDialog dialog = new()
        {
            Title = "Экспорт таблицы в CSV",
            FileName = SanitizeFileName(title) + ".csv",
            Filter = "CSV-файл (*.csv)|*.csv|Все файлы (*.*)|*.*",
            DefaultExt = ".csv",
            AddExtension = true,
            OverwritePrompt = true
        };

        if (dialog.ShowDialog() != true)
            return;

        try
        {
            StringBuilder builder = new();

            List<DataColumn> columns = table.Columns
                .Cast<DataColumn>()
                .Where(column => !column.ColumnName.StartsWith('_'))
                .ToList();

            builder.AppendLine(string.Join(";", columns.Select(column => Escape(column.ColumnName))));

            foreach (DataRow row in table.Rows)
            {
                IEnumerable<string> values = columns.Select(column =>
                {
                    object value = row[column];
                    if (value == DBNull.Value)
                        return string.Empty;
                    if (value is DateTime date)
                        return date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
                    return Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
                });

                builder.AppendLine(string.Join(";", values.Select(Escape)));
            }

            File.WriteAllText(dialog.FileName, builder.ToString(), new UTF8Encoding(true));
            Messages.ShowInfo($"Таблица «{title}» экспортирована в файл:\n{dialog.FileName}");
        }
        catch (Exception exception)
        {
            Messages.ShowError($"Не удалось сохранить файл.\n\n{exception.Message}");
        }
    }

    private static string Escape(string value) =>
        $"\"{value.Replace("\"", "\"\"")}\"";

    private static string SanitizeFileName(string name)
    {
        foreach (char invalid in Path.GetInvalidFileNameChars())
            name = name.Replace(invalid, '_');
        return name;
    }
}
