using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using GazpromNeftITO.Logic;
using GazpromNeftITO.Models;

namespace GazpromNeftITO.Windows;

/// <summary>
/// Универсальное окно ввода. Позволяет не дублировать XAML для каждой
/// справочной таблицы: набор полей описывается в коде страницы.
/// </summary>
public partial class EntityEditWindow : Window
{
    private readonly List<EditField> _fields;
    private readonly IReadOnlyDictionary<string, object?> _initial;
    private readonly Dictionary<string, FrameworkElement> _editors = new();

    public IReadOnlyDictionary<string, object?> Values { get; private set; } =
        new Dictionary<string, object?>();

    public EntityEditWindow(string title, string subtitle, IEnumerable<EditField> fields,
        IReadOnlyDictionary<string, object?>? initialValues = null)
    {
        InitializeComponent();

        _fields = fields.ToList();
        _initial = initialValues ?? new Dictionary<string, object?>();

        Title = title;
        TitleText.Text = title;
        SubtitleText.Text = subtitle;

        BuildFields();
    }

    private void BuildFields()
    {
        foreach (EditField field in _fields)
        {
            TextBlock label = new()
            {
                Text = field.Required ? $"{field.Label} *" : field.Label,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 8, 0, 4)
            };
            FieldsPanel.Children.Add(label);

            FrameworkElement editor = CreateEditor(field);
            _editors[field.Key] = editor;
            FieldsPanel.Children.Add(editor);

            if (!string.IsNullOrWhiteSpace(field.Hint))
            {
                FieldsPanel.Children.Add(new TextBlock
                {
                    Text = field.Hint,
                    Foreground = (System.Windows.Media.Brush)FindResource("TextSecondaryBrush"),
                    FontSize = 12,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, -4, 0, 4)
                });
            }
        }
    }

    private FrameworkElement CreateEditor(EditField field)
    {
        _initial.TryGetValue(field.Key, out object? initialValue);

        return field.Kind switch
        {
            EditFieldKind.Multiline => CreateMultiline(field, initialValue),
            EditFieldKind.Password => CreatePassword(field),
            EditFieldKind.Integer => CreateInteger(field, initialValue),
            EditFieldKind.Decimal => CreateDecimal(field, initialValue),
            EditFieldKind.Date => CreateDate(field, initialValue),
            EditFieldKind.Choice => CreateChoice(field, initialValue),
            _ => CreateText(field, initialValue)
        };
    }

    private static TextBox CreateText(EditField field, object? initialValue)
    {
        return new TextBox
        {
            Text = Convert.ToString(initialValue) ?? string.Empty,
            MaxLength = 150,
            ToolTip = field.Hint
        };
    }

    private static TextBox CreateMultiline(EditField field, object? initialValue)
    {
        return new TextBox
        {
            Text = Convert.ToString(initialValue) ?? string.Empty,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Height = 88,
            MaxLength = 1000,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            ToolTip = field.Hint
        };
    }

    private static PasswordBox CreatePassword(EditField field)
    {
        return new PasswordBox
        {
            MaxLength = 100,
            ToolTip = field.Hint
        };
    }

    private static TextBox CreateInteger(EditField field, object? initialValue)
    {
        TextBox box = new()
        {
            Text = initialValue is null || initialValue == DBNull.Value
                ? string.Empty
                : Convert.ToString(initialValue) ?? string.Empty,
            MaxLength = 9,
            ToolTip = field.Hint
        };
        box.PreviewTextInput += OnlyDigits_PreviewTextInput;
        return box;
    }

    private static TextBox CreateDecimal(EditField field, object? initialValue)
    {
        TextBox box = new()
        {
            Text = initialValue is null || initialValue == DBNull.Value
                ? string.Empty
                : Convert.ToDecimal(initialValue, CultureInfo.InvariantCulture)
                    .ToString("0.##", CultureInfo.CurrentCulture),
            MaxLength = 12,
            ToolTip = field.Hint
        };
        box.PreviewTextInput += Decimal_PreviewTextInput;
        return box;
    }

    private static DatePicker CreateDate(EditField field, object? initialValue)
    {
        DateTime? date = null;
        if (initialValue is DateTime dateTime)
            date = dateTime;
        else if (initialValue is string text && DateTime.TryParse(text, out DateTime parsed))
            date = parsed;

        return new DatePicker
        {
            SelectedDate = date,
            ToolTip = field.Hint,
            SelectedDateFormat = DatePickerFormat.Short
        };
    }

    private static ComboBox CreateChoice(EditField field, object? initialValue)
    {
        ComboBox box = new()
        {
            ItemsSource = field.Options ?? Array.Empty<LookupItem>(),
            DisplayMemberPath = nameof(LookupItem.Name),
            SelectedValuePath = nameof(LookupItem.Id),
            ToolTip = field.Hint
        };

        if (initialValue is not null && initialValue != DBNull.Value)
        {
            try
            {
                box.SelectedValue = Convert.ToInt32(initialValue);
            }
            catch
            {
                box.SelectedIndex = -1;
            }
        }

        return box;
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        Dictionary<string, object?> values = new();

        foreach (EditField field in _fields)
        {
            FrameworkElement editor = _editors[field.Key];
            object? value;

            switch (field.Kind)
            {
                case EditFieldKind.Password:
                {
                    string password = ((PasswordBox)editor).Password;
                    if (field.Required && string.IsNullOrWhiteSpace(password))
                    {
                        Messages.ShowWarning($"Заполните поле «{field.Label}».");
                        editor.Focus();
                        return;
                    }
                    value = password;
                    break;
                }
                case EditFieldKind.Integer:
                {
                    string text = ((TextBox)editor).Text.Trim();
                    if (text.Length == 0)
                    {
                        if (field.Required)
                        {
                            Messages.ShowWarning($"Заполните поле «{field.Label}».");
                            editor.Focus();
                            return;
                        }
                        value = null;
                        break;
                    }
                    if (!int.TryParse(text, out int number))
                    {
                        Messages.ShowWarning($"Поле «{field.Label}» должно содержать целое число.");
                        editor.Focus();
                        return;
                    }
                    value = number;
                    break;
                }
                case EditFieldKind.Decimal:
                {
                    string text = ((TextBox)editor).Text.Trim();
                    if (text.Length == 0)
                    {
                        if (field.Required)
                        {
                            Messages.ShowWarning($"Заполните поле «{field.Label}».");
                            editor.Focus();
                            return;
                        }
                        value = null;
                        break;
                    }

                    string normalized = text.Replace(" ", string.Empty).Replace(',', '.');
                    if (!decimal.TryParse(normalized, NumberStyles.Number,
                            CultureInfo.InvariantCulture, out decimal number))
                    {
                        Messages.ShowWarning($"Поле «{field.Label}» должно содержать число.");
                        editor.Focus();
                        return;
                    }
                    value = number;
                    break;
                }
                case EditFieldKind.Date:
                {
                    DateTime? date = ((DatePicker)editor).SelectedDate;
                    if (field.Required && date is null)
                    {
                        Messages.ShowWarning($"Выберите дату в поле «{field.Label}».");
                        editor.Focus();
                        return;
                    }
                    value = date;
                    break;
                }
                case EditFieldKind.Choice:
                {
                    object? selected = ((ComboBox)editor).SelectedValue;
                    if (field.Required && selected is null)
                    {
                        Messages.ShowWarning($"Выберите значение в поле «{field.Label}».");
                        editor.Focus();
                        return;
                    }
                    value = selected is null ? null : Convert.ToInt32(selected);
                    break;
                }
                default:
                {
                    string text = ((TextBox)editor).Text.Trim();
                    if (field.Required && text.Length == 0)
                    {
                        Messages.ShowWarning($"Заполните поле «{field.Label}».");
                        editor.Focus();
                        return;
                    }
                    value = text;
                    break;
                }
            }

            values[field.Key] = value;
        }

        Values = values;
        DialogResult = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private static void OnlyDigits_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        e.Handled = !e.Text.All(char.IsDigit);
    }

    private static void Decimal_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        e.Handled = !e.Text.All(ch => char.IsDigit(ch) || ch is ',' or '.' or '-');
    }
}
