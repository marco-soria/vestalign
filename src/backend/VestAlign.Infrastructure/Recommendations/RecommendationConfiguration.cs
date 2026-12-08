using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VestAlign.Domain.Assessments;
using VestAlign.Domain.Recommendations;
using VestAlign.Domain.Users;

namespace VestAlign.Infrastructure.Recommendations;

/// <summary>
/// Queried fields and the profile as columns; primary pick and shortlist (with their citations), outcomes, counts and
/// notices as jsonb. One per
/// assessment (unique <c>assessment_id</c>). Recommendations are immutable, so the comparer only needs references.
/// </summary>
internal sealed class RecommendationConfiguration : IEntityTypeConfiguration<Recommendation>
{
    public const string Table = "recommendations";
    private const int EnumMaxLength = 32;

    /// <summary>Shared with <see cref="RecommendationRepository"/>, which writes the row with SQL.</summary>
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public void Configure(EntityTypeBuilder<Recommendation> builder)
    {
        builder.ToTable(Table);
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasConversion(id => id.Value, value => new RecommendationId(value)).ValueGeneratedNever();
        builder.Property(r => r.OwnerId).HasConversion(id => id.Value, value => new UserId(value)).IsRequired();
        builder.HasOne<User>().WithMany().HasForeignKey(r => r.OwnerId).OnDelete(DeleteBehavior.Cascade);
        builder.Property(r => r.AssessmentId).HasConversion(id => id.Value, value => new AssessmentId(value)).IsRequired();
        builder.HasOne<Assessment>().WithOne().HasForeignKey<Recommendation>(r => r.AssessmentId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(r => r.AssessmentId).IsUnique();
        builder.Property(r => r.CreatedAt).IsRequired();
        builder.Property(r => r.EvaluationYear).IsRequired();
        builder.Property(r => r.SuitabilityPolicyVersion).IsRequired();
        builder.Property(r => r.CatalogPolicyVersion).IsRequired();
        builder.Property(r => r.CatalogSnapshotDate).IsRequired();
        builder.ComplexProperty(r => r.Profile, profile =>
        {
            profile.Property(p => p.Level).HasColumnName("profile").HasConversion<string>().HasMaxLength(EnumMaxLength);
            profile.Property(p => p.HorizonBand).HasColumnName("horizon_band").HasConversion<string>().HasMaxLength(EnumMaxLength);
            profile.Property(p => p.MaxInstrumentRisk).HasColumnName("max_instrument_risk");
            profile.Property(p => p.TargetEquityShare).HasColumnName("target_equity_share");
        });
        builder.Property(r => r.PrimaryTicker).HasMaxLength(8);
        // Null for recommendations created before citations (Brief #15).
        builder.Property(r => r.CitationPolicyVersion);
        // Rows created before the narrative (Brief #19) were migrated to version 1; there is no database default.
        builder.Property(r => r.NarrativeTemplateVersion).IsRequired();
        builder.Property(r => r.Details)
            .HasColumnType("jsonb")
            .HasConversion(
                details => JsonSerializer.Serialize(details, Json),
                json => JsonSerializer.Deserialize<RecommendationDetails>(json, Json)!,
                new ValueComparer<RecommendationDetails>((left, right) => ReferenceEquals(left, right), d => d.GetHashCode(), d => d))
            .IsRequired();
        builder.Ignore(r => r.DomainEvents);
    }
}
