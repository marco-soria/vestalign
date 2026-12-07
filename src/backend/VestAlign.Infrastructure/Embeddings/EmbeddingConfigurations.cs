using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VestAlign.Domain.Embeddings;
using VestAlign.Domain.Prospectuses;

namespace VestAlign.Infrastructure.Embeddings;

internal static class EmbeddingColumns
{
    /// <summary>Fixed by the migration; a seed of another dimension is rejected before it reaches the table.</summary>
    public static readonly string VectorType = $"vector({EmbeddingModelInfo.StoredDimension})";

    public const int EnumMaxLength = 32;
}

internal sealed class ProspectusChunkEmbeddingConfiguration : IEntityTypeConfiguration<ProspectusChunkEmbedding>
{
    public const string Table = "prospectus_chunk_embeddings";

    public void Configure(EntityTypeBuilder<ProspectusChunkEmbedding> builder)
    {
        builder.ToTable(Table);
        builder.HasKey(e => e.ChunkId);
        builder.Property(e => e.ChunkId).HasMaxLength(64);
        builder.Property(e => e.Ticker).HasMaxLength(5);
        builder.Property(e => e.DocumentHashPrefix).HasMaxLength(DocumentHash.PrefixLength).IsFixedLength();
        builder.Property(e => e.Section).HasConversion<string>().HasMaxLength(EmbeddingColumns.EnumMaxLength);
        builder.Property(e => e.TextFingerprint).HasMaxLength(ChunkFingerprint.Length).IsFixedLength();
        builder.Property(e => e.Embedding).HasColumnType(EmbeddingColumns.VectorType);
        // Cosine distance (ADR-0009): HNSW needs no training data and fits a few hundred rows.
        builder.HasIndex(e => e.Embedding).HasMethod("hnsw").HasOperators("vector_cosine_ops")
            .HasDatabaseName("ix_prospectus_chunk_embeddings_embedding_cosine");
        builder.HasIndex(e => new { e.Ticker, e.DocumentHashPrefix }).HasDatabaseName("ix_prospectus_chunk_embeddings_ticker_hash");
    }
}

internal sealed class RiskTopicEmbeddingConfiguration : IEntityTypeConfiguration<RiskTopicEmbedding>
{
    public const string Table = "risk_topic_embeddings";

    public void Configure(EntityTypeBuilder<RiskTopicEmbedding> builder)
    {
        builder.ToTable(Table);
        builder.HasKey(e => e.Code);
        builder.Property(e => e.Code).HasMaxLength(EmbeddingColumns.EnumMaxLength);
        builder.Property(e => e.Embedding).HasColumnType(EmbeddingColumns.VectorType);
    }
}

internal sealed class EmbeddingSeedImportConfiguration : IEntityTypeConfiguration<EmbeddingSeedImportRecord>
{
    public const string Table = "embedding_seed_imports";

    public void Configure(EntityTypeBuilder<EmbeddingSeedImportRecord> builder)
    {
        builder.ToTable(Table);
        builder.HasKey(e => e.SeedFileHash);
        builder.Property(e => e.SeedFileHash).HasMaxLength(64).IsFixedLength();
    }
}
