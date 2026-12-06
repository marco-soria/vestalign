using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using VestAlign.Domain.Assessments;
using VestAlign.Domain.Users;

namespace VestAlign.Infrastructure.Assessments;

/// <summary>
/// Queried fields as columns; answers and the remaining result details as jsonb through System.Text.Json converters.
/// Assessments are immutable, so the comparers only need reference snapshots.
/// </summary>
internal sealed class AssessmentConfiguration : IEntityTypeConfiguration<Assessment>
{
    public const string Table = "assessments";
    private const int EnumMaxLength = 32;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public void Configure(EntityTypeBuilder<Assessment> builder)
    {
        builder.ToTable(Table);
        builder.HasKey(assessment => assessment.Id);
        builder.Property(assessment => assessment.Id)
            .HasConversion(id => id.Value, value => new AssessmentId(value)).ValueGeneratedNever();
        builder.Property(assessment => assessment.OwnerId)
            .HasConversion(id => id.Value, value => new UserId(value)).IsRequired();
        builder.HasOne<User>().WithMany().HasForeignKey(assessment => assessment.OwnerId).OnDelete(DeleteBehavior.Cascade);
        builder.Property(assessment => assessment.PolicyVersion).IsRequired();
        builder.Property(assessment => assessment.CompletedAt).IsRequired();
        builder.Property(assessment => assessment.Answers)
            .HasColumnType("jsonb")
            .HasConversion(JsonConverter<IReadOnlyList<AnswerSnapshot>>(), ImmutableComparer<IReadOnlyList<AnswerSnapshot>>())
            .IsRequired();
        builder.ComplexProperty(assessment => assessment.Profile, profile =>
        {
            profile.Property(p => p.Profile).HasColumnName("profile").HasConversion<string>().HasMaxLength(EnumMaxLength);
            profile.Property(p => p.CapacityScore).HasColumnName("capacity_score");
            profile.Property(p => p.ToleranceScore).HasColumnName("tolerance_score");
            profile.Property(p => p.BindingAxis).HasColumnName("binding_axis").HasConversion<string>().HasMaxLength(EnumMaxLength);
            profile.Property(p => p.HorizonBand).HasColumnName("horizon_band").HasConversion<string>().HasMaxLength(EnumMaxLength);
            profile.Property(p => p.Details)
                .HasColumnName("result_details")
                .HasColumnType("jsonb")
                .HasConversion(JsonConverter<ProfileDetails>(), ImmutableComparer<ProfileDetails>())
                .IsRequired();
        });
        // Current profile and history: the owner's rows, newest first.
        builder.HasIndex(assessment => new { assessment.OwnerId, assessment.CompletedAt })
            .IsDescending(false, true)
            .HasDatabaseName("ix_assessments_owner_id_completed_at");
        builder.Ignore(assessment => assessment.DomainEvents);
    }

    private static ValueConverter<T, string> JsonConverter<T>() =>
        new(value => JsonSerializer.Serialize(value, Json), json => JsonSerializer.Deserialize<T>(json, Json)!);

    private static ValueComparer<T> ImmutableComparer<T>()
        where T : class =>
        new((left, right) => ReferenceEquals(left, right), value => value.GetHashCode(), value => value);
}
