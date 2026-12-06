using VestAlign.Domain.Common;

namespace VestAlign.Domain.Users;

/// <summary>
/// Who the identity provider says the caller is: the token's issuer and its <c>oid</c> (ADR-0006). The pair is unique;
/// nothing else from the token (name, email, other claims) is kept.
/// </summary>
public sealed record ExternalIdentity
{
    public const int MaxLength = 256;

    public static readonly Error IssuerInvalid =
        Error.Unauthorized("User.IssuerInvalid", "The token has no usable issuer.");

    public static readonly Error SubjectInvalid =
        Error.Unauthorized("User.SubjectInvalid", "The token has no usable object id.");

    private ExternalIdentity(string issuer, string subject)
    {
        Issuer = issuer;
        Subject = subject;
    }

    public string Issuer { get; }

    public string Subject { get; }

    /// <summary>Both values must be non-blank, at most <see cref="MaxLength"/> characters and free of whitespace.</summary>
    public static Result<ExternalIdentity> Create(string? issuer, string? subject)
    {
        if (!IsUsable(issuer))
        {
            return IssuerInvalid;
        }

        if (!IsUsable(subject))
        {
            return SubjectInvalid;
        }

        return new ExternalIdentity(issuer, subject);
    }

    private static bool IsUsable([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? value) =>
        !string.IsNullOrEmpty(value) && value.Length <= MaxLength && !value.Any(c => char.IsWhiteSpace(c) || char.IsControl(c));
}
