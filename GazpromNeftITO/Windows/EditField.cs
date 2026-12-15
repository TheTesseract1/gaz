using GazpromNeftITO.Models;

namespace GazpromNeftITO.Windows;

public enum EditFieldKind
{
    Text,
    Multiline,
    Password,
    Integer,
    Decimal,
    Date,
    Choice
}

/// <summary>
/// Описание одного поля универсального диалога редактирования.
/// </summary>
public sealed class EditField
{
    public string Key { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
    public EditFieldKind Kind { get; init; }
    public bool Required { get; init; }
    public string? Hint { get; init; }
    public IReadOnlyList<LookupItem>? Options { get; init; }

    public static EditField Text(string key, string label, bool required = true, string? hint = null) =>
        new() { Key = key, Label = label, Kind = EditFieldKind.Text, Required = required, Hint = hint };

    public static EditField Multiline(string key, string label, bool required = false, string? hint = null) =>
        new() { Key = key, Label = label, Kind = EditFieldKind.Multiline, Required = required, Hint = hint };

    public static EditField Password(string key, string label, bool required = true, string? hint = null) =>
        new() { Key = key, Label = label, Kind = EditFieldKind.Password, Required = required, Hint = hint };

    public static EditField Integer(string key, string label, bool required = true, string? hint = null) =>
        new() { Key = key, Label = label, Kind = EditFieldKind.Integer, Required = required, Hint = hint };

    public static EditField Decimal(string key, string label, bool required = false, string? hint = null) =>
        new() { Key = key, Label = label, Kind = EditFieldKind.Decimal, Required = required, Hint = hint };

    public static EditField Date(string key, string label, bool required = false, string? hint = null) =>
        new() { Key = key, Label = label, Kind = EditFieldKind.Date, Required = required, Hint = hint };

    public static EditField Choice(string key, string label, IReadOnlyList<LookupItem> options,
        bool required = true, string? hint = null) =>
        new()
        {
            Key = key,
            Label = label,
            Kind = EditFieldKind.Choice,
            Required = required,
            Hint = hint,
            Options = options
        };
}
