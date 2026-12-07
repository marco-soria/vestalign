using VestAlign.Domain.Common;

namespace VestAlign.Domain.Embeddings;

/// <summary>
/// The embedding model a seed was computed with: its name (with tag), its digest (64 lower-case hex characters) and the
/// vector dimension. A vector is only comparable with vectors of the same model.
/// </summary>
public sealed record EmbeddingModelInfo
{
    /// <summary>The dimension of the stored vector columns (<c>vector(768)</c>), fixed by the migration.</summary>
    public const int StoredDimension = 768;

    public static readonly Error Invalid = new(
        "Embeddings.ModelInvalid",
        "An embedding model needs a name, a 64-character lower-case hex digest and a positive dimension.",
        ErrorType.Validation);

    private EmbeddingModelInfo(string name, string digest, int dimension)
    {
        Name = name;
        Digest = digest;
        Dimension = dimension;
    }

    public string Name { get; }

    public string Digest { get; }

    public int Dimension { get; }

    public static Result<EmbeddingModelInfo> Create(string? name, string? digest, int dimension) =>
        !string.IsNullOrWhiteSpace(name) && name.Trim() == name
        && digest is { Length: 64 } && digest.All(char.IsAsciiHexDigitLower)
        && dimension > 0
            ? new EmbeddingModelInfo(name, digest, dimension)
            : Invalid;
}
