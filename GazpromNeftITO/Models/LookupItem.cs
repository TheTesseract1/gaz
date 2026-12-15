namespace GazpromNeftITO.Models;

/// <summary>
/// Универсальная пара «идентификатор — отображаемое имя» для выпадающих списков.
/// </summary>
public sealed class LookupItem
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;

    public override string ToString() => Name;
}
