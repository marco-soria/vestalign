using System.Security.Cryptography;

namespace VestAlign.Domain.Prospectuses;

/// <summary>The SHA-256 of a prospectus file as 64 lower-case hex characters; chunk ids build on it (ADR-0009).</summary>
public sealed record DocumentHash
{
    public const int PrefixLength = 12;

    private DocumentHash(string value) => Value = value;

    public string Value { get; }

    /// <summary>The first <see cref="PrefixLength"/> characters: enough to tell documents apart in logs and responses.</summary>
    public string Prefix => Value[..PrefixLength];

    public static DocumentHash Of(ReadOnlySpan<byte> content) => new(Convert.ToHexStringLower(SHA256.HashData(content)));

    /// <summary>For stored values only; throws on anything but 64 lower-case hex characters.</summary>
    public static DocumentHash FromStored(string value) =>
        value is { Length: 64 } && value.All(char.IsAsciiHexDigitLower)
            ? new DocumentHash(value)
            : throw new ArgumentException("A document hash is 64 lower-case hex characters.", nameof(value));

    public override string ToString() => Value;
}
