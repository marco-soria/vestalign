using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VestAlign.Domain.Catalog;

namespace VestAlign.Infrastructure.Catalog;

internal sealed class InstrumentConfiguration : IEntityTypeConfiguration<Instrument>
{
    public const string VersionProperty = "Version";

    public const string Table = "instruments";
    private const int EnumMaxLength = 32;

    public void Configure(EntityTypeBuilder<Instrument> builder)
    {
        builder.ToTable(Table);
        builder.HasKey(instrument => instrument.Id);
        builder.Property(instrument => instrument.Id)
            .HasConversion(id => id.Value, value => new InstrumentId(value)).ValueGeneratedNever();
        builder.Property(instrument => instrument.Ticker)
            .HasConversion(ticker => ticker.Value, value => Ticker.Create(value).Value).HasMaxLength(5).IsRequired();
        builder.HasIndex(instrument => instrument.Ticker).IsUnique().HasDatabaseName("ux_instruments_ticker");
        builder.Property(instrument => instrument.IsActive).IsRequired();
        builder.Property(instrument => instrument.LastSnapshotDate).IsRequired();
        // xmin as the concurrency token for the admin changes of Brief #13 (backend rules).
        builder.Property<uint>(VersionProperty).IsRowVersion();
        builder.ComplexProperty(instrument => instrument.Attributes, a =>
        {
            a.Property(x => x.VanguardFundId).HasColumnName("vanguard_fund_id").HasMaxLength(4);
            a.Property(x => x.Name).HasColumnName("name");
            a.Property(x => x.Vehicle).HasColumnName("vehicle").HasConversion<string>().HasMaxLength(EnumMaxLength);
            a.Property(x => x.AssetClass).HasColumnName("asset_class").HasConversion<string>().HasMaxLength(EnumMaxLength);
            a.Property(x => x.VanguardStyle).HasColumnName("vanguard_style");
            a.Property(x => x.VanguardType).HasColumnName("vanguard_type");
            a.Property(x => x.VanguardCategory).HasColumnName("vanguard_category");
            a.Property(x => x.ManagementStyle).HasColumnName("management_style").HasConversion<string>().HasMaxLength(EnumMaxLength);
            a.Property(x => x.ExpenseRatioPercent).HasColumnName("expense_ratio_percent").HasPrecision(6, 4);
            a.Property(x => x.ExpenseRatioAsOf).HasColumnName("expense_ratio_as_of");
            a.Property(x => x.RiskLevel).HasColumnName("risk_level");
            a.Property(x => x.MinimumInitialInvestmentUsd).HasColumnName("minimum_initial_investment_usd");
            a.Property(x => x.InceptionDate).HasColumnName("inception_date");
            a.Property(x => x.HorizonClass).HasColumnName("horizon_class").HasConversion<string>().HasMaxLength(EnumMaxLength);
            a.Property(x => x.EquitySharePercent).HasColumnName("equity_share_percent").HasPrecision(5, 2);
            a.Property(x => x.TargetYear).HasColumnName("target_year");
            a.Property(x => x.ProfileUrl).HasColumnName("profile_url");
            a.Property(x => x.LiteratureUrl).HasColumnName("literature_url");
            a.Property(x => x.SummaryProspectusUrl).HasColumnName("summary_prospectus_url");
        });
        builder.Ignore(instrument => instrument.DomainEvents);
    }
}
