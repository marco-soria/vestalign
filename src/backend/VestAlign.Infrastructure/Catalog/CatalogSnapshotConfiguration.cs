using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VestAlign.Domain.Catalog;

namespace VestAlign.Infrastructure.Catalog;

internal sealed class CatalogSnapshotConfiguration : IEntityTypeConfiguration<CatalogSnapshot>
{
    public const string Table = "catalog_snapshots";

    public void Configure(EntityTypeBuilder<CatalogSnapshot> builder)
    {
        builder.ToTable(Table);
        builder.HasKey(snapshot => snapshot.Id);
        builder.Property(snapshot => snapshot.Id)
            .HasConversion(id => id.Value, value => new CatalogSnapshotId(value)).ValueGeneratedNever();
        builder.Property(snapshot => snapshot.Source).IsRequired();
        // A snapshot is imported once; a second import of the same date would be a bug.
        builder.HasIndex(snapshot => snapshot.SnapshotDate).IsUnique().HasDatabaseName("ux_catalog_snapshots_snapshot_date");
        builder.Ignore(snapshot => snapshot.DomainEvents);
    }
}
