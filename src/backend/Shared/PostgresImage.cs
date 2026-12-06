namespace VestAlign.Shared;

/// <summary>
/// The PostgreSQL image, linked as source into the AppHost and the tests so the local database and the integration
/// test container cannot drift. PostgreSQL 18 with pgvector (VA-R-005), pinned by the multi-arch index digest of
/// pgvector/pgvector:pg18-trixie (resolved 2026-12-05, pgvector 0.8.7, PostgreSQL 18.7). Refresh the digest
/// deliberately, never by tag drift.
/// </summary>
internal static class PostgresImage
{
    public const string Image = "pgvector/pgvector";
    public const string Tag = "pg18-trixie";
    public const string Sha256 = "ab49524d18df7200b74ac9a475e1db6297fc1eb57da4c214c63d10ecc4b754fa";

    /// <summary>The image reference by digest, as a container runtime pulls it.</summary>
    public const string Reference = $"{Image}:{Tag}@sha256:{Sha256}";
}
