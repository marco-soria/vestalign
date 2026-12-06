using System.Diagnostics.CodeAnalysis;

namespace VestAlign.Domain.Suitability;

internal static class SuitabilityCode
{
    public const int MaxLength = 64;

    public static bool IsValid([NotNullWhen(true)] string? value) =>
        !string.IsNullOrEmpty(value)
        && value.Length <= MaxLength
        && char.IsAsciiLetterUpper(value[0])
        && value.All(c => char.IsAsciiLetterUpper(c) || char.IsAsciiDigit(c) || c == '_');
}
