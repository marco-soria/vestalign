using System.Text.RegularExpressions;
using VestAlign.Domain.Common;

namespace VestAlign.Domain.Catalog;

/// <summary>An exchange ticker: 1 to 5 upper-case letters (A–Z).</summary>
public sealed partial record Ticker
{
    public static readonly Error Invalid =
        new("Catalog.TickerInvalid", "A ticker must be 1 to 5 upper-case letters.", ErrorType.Validation);

    private Ticker(string value) => Value = value;

    public string Value { get; }

    public static Result<Ticker> Create(string? value) =>
        value is not null && Pattern().IsMatch(value) ? new Ticker(value) : Invalid;

    public override string ToString() => Value;

    [GeneratedRegex("^[A-Z]{1,5}$", RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();
}
