using System.Text.RegularExpressions;
using VestAlign.Domain.Common;

namespace VestAlign.Domain.Catalog;

/// <summary>Vanguard's fund number, four digits with leading zeros (e.g. <c>0033</c>).</summary>
public sealed partial record VanguardFundId
{
    public static readonly Error Invalid =
        new("Catalog.FundIdInvalid", "A Vanguard fund id must be four digits.", ErrorType.Validation);

    private VanguardFundId(string value) => Value = value;

    public string Value { get; }

    public static Result<VanguardFundId> Create(string? value) =>
        value is not null && Pattern().IsMatch(value) ? new VanguardFundId(value) : Invalid;

    [GeneratedRegex("^[0-9]{4}$", RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();
}
