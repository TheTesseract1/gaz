using System.Data;
using System.Windows;
using System.Windows.Controls;
using GazpromNeftITO.Data;
using GazpromNeftITO.Logic;
using GazpromNeftITO.Models;

namespace GazpromNeftITO.Pages;

public partial class ReferencesPage : Page
{
    private bool _loaded;

    public ReferencesPage()
    {
        InitializeComponent();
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

        try
        {
            foreach (ReferenceTableInfo info in DataService.GetReferenceTables())
            {
                DataTable table = DataService.GetReferenceTable(info.Table);

                DataGrid grid = new()
                {
                    ItemsSource = table.DefaultView,
                    AutoGenerateColumns = true,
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
}
