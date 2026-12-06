using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Prospectuses;

namespace VestAlign.Infrastructure.Prospectuses;

internal sealed class ProspectusDocumentConfiguration : IEntityTypeConfiguration<ProspectusDocument>
{
    public const string Table = "prospectus_documents";
    public const string SectionsTable = "prospectus_sections";
    public const string CurrentConstraint = "ex_prospectus_documents_one_current";
    private const int EnumMaxLength = 32;

    public void Configure(EntityTypeBuilder<ProspectusDocument> builder)
    {
        builder.ToTable(Table);
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).HasConversion(id => id.Value, value => new ProspectusDocumentId(value)).ValueGeneratedNever();
        builder.Property(d => d.InstrumentId).HasConversion(id => id.Value, value => new InstrumentId(value)).IsRequired();
        builder.HasOne<Instrument>().WithMany().HasForeignKey(d => d.InstrumentId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(d => d.Hash)
            .HasColumnName("sha256").HasConversion(h => h.Value, value => DocumentHash.FromStored(value))
            .HasMaxLength(64).IsFixedLength().IsRequired();
        builder.ComplexProperty(d => d.Source, s =>
        {
            s.Property(x => x.Kind).HasColumnName("source_kind").HasConversion<string>().HasMaxLength(EnumMaxLength);
            s.Property(x => x.Url).HasColumnName("source_url");
        });
        builder.Property(d => d.PageCount).IsRequired();
        builder.Property(d => d.IngestedAt).IsRequired();
        builder.Property(d => d.IsCurrent).IsRequired();
        builder.Property<uint>("Version").IsRowVersion();
        builder.HasIndex(d => new { d.InstrumentId, d.Hash }).IsUnique().HasDatabaseName("ux_prospectus_documents_instrument_sha256");
        // One current document per instrument: the deferrable exclusion constraint CurrentConstraint, created in the
        // AddProspectuses migration (EF Core cannot model it). Deferred to commit, so a swap of the current document may
        // update the two rows in any order.
        builder.OwnsMany(d => d.Sections, s =>
        {
            s.ToTable(SectionsTable);
            s.WithOwner().HasForeignKey("ProspectusDocumentId");
            s.Property(x => x.Kind).HasConversion<string>().HasMaxLength(EnumMaxLength);
            s.HasKey("ProspectusDocumentId", nameof(ProspectusSection.Kind));
            s.Property(x => x.Ordinal).IsRequired();
            s.Property(x => x.Text).HasMaxLength(ProspectusSection.MaxTextLength).IsRequired();
            s.Property(x => x.IsTruncated).IsRequired();
        });
        builder.Navigation(d => d.Sections).HasField("_sections").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Ignore(d => d.MissingKinds);
        builder.Ignore(d => d.Warnings);
        builder.Ignore(d => d.DomainEvents);
    }
}
