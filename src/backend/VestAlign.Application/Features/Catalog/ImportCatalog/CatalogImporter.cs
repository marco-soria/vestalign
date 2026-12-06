using System.Globalization;
using VestAlign.Application.Abstractions.Persistence;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Catalog.ImportCatalog;

/// <summary>What an import did. <see cref="Imported"/> is false when the catalog already had this snapshot or a newer one.</summary>
public sealed record CatalogImportResult(DateOnly SnapshotDate, bool Imported, int Added, int Updated, int Deactivated);

/// <summary>
/// Applies a manifest to the catalog (Brief #11): upsert by ticker; new instruments start active; an existing one keeps
/// <see cref="Instrument.IsActive"/>; one missing from the snapshot is deactivated, never deleted. Every import writes a
/// <see cref="CatalogSnapshot"/> and invalidates the catalog cache. The manifest is validated even when its snapshot is
/// already imported, so a broken file never goes unnoticed. Callers serialise imports (the startup advisory lock).
/// </summary>
public sealed class CatalogImporter(
    IInstrumentRepository instruments,
    ICatalogSnapshotRepository snapshots,
    IUnitOfWork unitOfWork,
    ICatalogCache cache,
    TimeProvider time)
{
    public const string EmptyCode = "Catalog.ManifestEmpty";
    public const string DuplicateTickerCode = "Catalog.TickerDuplicate";
    public const string ValueNotAllowedCode = "Catalog.ValueNotAllowed";

    // The manifest writes the vehicle as Vanguard does; every other enum uses the member names.
    private static readonly Dictionary<string, Vehicle> Vehicles = new(StringComparer.Ordinal)
    {
        ["ETF"] = Vehicle.Etf,
        ["MutualFund"] = Vehicle.MutualFund,
    };

    public async Task<Result<CatalogImportResult>> ImportAsync(CatalogManifest manifest, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        var parsed = Parse(manifest);
        if (parsed.IsFailure)
        {
            return parsed.Error;
        }

        var latest = await snapshots.GetLatestAsync(cancellationToken);
        if (latest is not null && manifest.SnapshotDate <= latest.SnapshotDate)
        {
            return new CatalogImportResult(latest.SnapshotDate, false, 0, 0, 0);
        }

        var incoming = parsed.Value;
        var existing = await instruments.ListAllAsync(cancellationToken);
        int added = 0, updated = 0, deactivated = 0;
        foreach (var instrument in existing)
        {
            if (incoming.Remove(instrument.Ticker, out var attributes))
            {
                updated += instrument.ApplySnapshot(attributes, manifest.SnapshotDate) ? 1 : 0;
            }
            else if (instrument.IsActive)
            {
                instrument.Deactivate();
                deactivated++;
            }
        }

        foreach (var (ticker, attributes) in incoming)
        {
            instruments.Add(Instrument.Create(ticker, attributes, manifest.SnapshotDate));
            added++;
        }

        snapshots.Add(CatalogSnapshot.Record(
            manifest.SnapshotDate, manifest.Source, time.GetUtcNow(), added, updated, deactivated));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await cache.InvalidateAsync(cancellationToken);
        return new CatalogImportResult(manifest.SnapshotDate, true, added, updated, deactivated);
    }

    /// <summary>Every entry checked; all field errors returned at once, named <c>instruments[i].field</c>.</summary>
    private static Result<Dictionary<Ticker, InstrumentAttributes>> Parse(CatalogManifest manifest)
    {
        var errors = new List<FieldError>();
        if (string.IsNullOrWhiteSpace(manifest.Source))
        {
            errors.Add(new FieldError("source", InstrumentAttributes.RequiredCode, "The field is required."));
        }

        if (manifest.Instruments is not { Count: > 0 })
        {
            errors.Add(new FieldError("instruments", EmptyCode, "The manifest lists no instruments."));
            return new ValidationError(errors);
        }

        var parsed = new Dictionary<Ticker, InstrumentAttributes>();
        for (var i = 0; i < manifest.Instruments.Count; i++)
        {
            var prefix = string.Create(CultureInfo.InvariantCulture, $"instruments[{i}].");
            var entryErrors = new List<FieldError>();
            var entry = manifest.Instruments[i];
            var ticker = Ticker.Create(entry.Ticker);
            if (ticker.IsFailure)
            {
                entryErrors.Add(new FieldError("ticker", ticker.Error.Code, ticker.Error.Message));
            }
            else if (parsed.ContainsKey(ticker.Value))
            {
                entryErrors.Add(new FieldError("ticker", DuplicateTickerCode, "The ticker is listed more than once."));
            }

            var vehicle = Vehicles.TryGetValue(entry.Vehicle ?? "", out var v) ? v : Invalid<Vehicle>(entryErrors, "vehicle");
            var assetClass = ParseEnum<AssetClass>(entryErrors, "assetClass", entry.AssetClass);
            var style = ParseEnum<ManagementStyle>(entryErrors, "managementStyle", entry.ManagementStyle);
            var horizonClass = ParseEnum<HorizonClass>(entryErrors, "horizonClass", entry.HorizonClass);
            if (entryErrors.Count == 0)
            {
                var attributes = InstrumentAttributes.Create(
                    entry.VanguardFundId, entry.Name, vehicle, assetClass, entry.VanguardStyle, entry.VanguardType,
                    entry.VanguardCategory, style, entry.ExpenseRatioPercent, entry.ExpenseRatioAsOf, entry.VanguardRiskLevel,
                    entry.MinimumInitialInvestmentUsd, entry.InceptionDate, horizonClass, entry.EquitySharePercent,
                    entry.TargetYear, entry.ProfileUrl, entry.LiteratureUrl, entry.SummaryProspectusUrl);
                if (attributes.IsSuccess)
                {
                    parsed.Add(ticker.Value, attributes.Value);
                }
                else
                {
                    entryErrors.AddRange(((ValidationError)attributes.Error).Errors);
                }
            }

            errors.AddRange(entryErrors.Select(e => e with { Field = prefix + e.Field }));
        }

        return errors.Count > 0 ? new ValidationError(errors) : parsed;
    }

    // Names only: Enum.TryParse would also take numbers and other casings.
    private static T ParseEnum<T>(List<FieldError> errors, string field, string? value)
        where T : struct, Enum =>
        value is not null && Enum.GetNames<T>().Contains(value, StringComparer.Ordinal)
            ? Enum.Parse<T>(value)
            : Invalid<T>(errors, field);

    private static T Invalid<T>(List<FieldError> errors, string field)
        where T : struct, Enum
    {
        errors.Add(new FieldError(field, ValueNotAllowedCode, "The value is not one of the allowed values."));
        return default;
    }
}
