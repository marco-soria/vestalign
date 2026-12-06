using VestAlign.Domain.Common;
using VestAlign.Domain.Suitability;

namespace VestAlign.Domain.Catalog;

/// <summary>
/// Everything a catalog snapshot says about one instrument, except its ticker (the identity). Vanguard attributes are
/// kept as published; <see cref="HorizonClass"/>, <see cref="EquitySharePercent"/> and <see cref="TargetYear"/> are
/// VestAlign's (ADR-0007). Stored as plain values; <see cref="Create"/> checks them with the catalog value objects.
/// </summary>
public sealed record InstrumentAttributes
{
    /// <summary>The only host the app may fetch a prospectus from (ADR-0007).</summary>
    public const string ProspectusHost = "personal1.vanguard.com";

    public const string RequiredCode = "Catalog.Required";
    public const string NegativeMinimumCode = "Catalog.MinimumInvestmentNegative";
    public const string UrlHostNotAllowedCode = "Catalog.UrlHostNotAllowed";
    public const string EquityShareNotAllowedCode = "Catalog.EquityShareNotAllowed";
    public const string TargetYearRequiredCode = "Catalog.TargetYearRequired";
    public const string TargetYearNotAllowedCode = "Catalog.TargetYearNotAllowed";

    /// <summary>Hosts of the public profile and literature pages.</summary>
    public static readonly IReadOnlySet<string> PageHosts =
        new HashSet<string>(["investor.vanguard.com", ProspectusHost], StringComparer.Ordinal);

    private InstrumentAttributes()
    {
    }

    public string VanguardFundId { get; private init; } = "";

    public string Name { get; private init; } = "";

    public Vehicle Vehicle { get; private init; }

    public AssetClass AssetClass { get; private init; }

    public string VanguardStyle { get; private init; } = "";

    public string VanguardType { get; private init; } = "";

    /// <summary>Drives the one-per-category shortlist rule (Phase 3).</summary>
    public string VanguardCategory { get; private init; } = "";

    public ManagementStyle ManagementStyle { get; private init; }

    public decimal ExpenseRatioPercent { get; private init; }

    public DateOnly ExpenseRatioAsOf { get; private init; }

    /// <summary>Vanguard risk/reward scale, 1 to 5.</summary>
    public int RiskLevel { get; private init; }

    /// <summary>Informational only in v1; 0 for ETFs.</summary>
    public int MinimumInitialInvestmentUsd { get; private init; }

    public DateOnly InceptionDate { get; private init; }

    public HorizonClass HorizonClass { get; private init; }

    /// <summary>Allocation classes with a fixed policy allocation only.</summary>
    public decimal? EquitySharePercent { get; private init; }

    /// <summary><see cref="HorizonClass.TargetDate"/> only, where it is required.</summary>
    public int? TargetYear { get; private init; }

    public string ProfileUrl { get; private init; } = "";

    public string LiteratureUrl { get; private init; } = "";

    /// <summary>The only URL the app may fetch, from <see cref="ProspectusHost"/>.</summary>
    public string SummaryProspectusUrl { get; private init; } = "";

    /// <summary>
    /// Checks every field and returns all failures at once as a <see cref="ValidationError"/>; field names are the
    /// manifest's.
    /// </summary>
    public static Result<InstrumentAttributes> Create(
        string vanguardFundId,
        string name,
        Vehicle vehicle,
        AssetClass assetClass,
        string vanguardStyle,
        string vanguardType,
        string vanguardCategory,
        ManagementStyle managementStyle,
        decimal expenseRatioPercent,
        DateOnly expenseRatioAsOf,
        int riskLevel,
        int minimumInitialInvestmentUsd,
        DateOnly inceptionDate,
        HorizonClass horizonClass,
        decimal? equitySharePercent,
        int? targetYear,
        string profileUrl,
        string literatureUrl,
        string summaryProspectusUrl)
    {
        var errors = new List<FieldError>();
        Check(errors, "vanguardFundId", Catalog.VanguardFundId.Create(vanguardFundId));
        Required(errors, "name", name);
        Required(errors, "vanguardStyle", vanguardStyle);
        Required(errors, "vanguardType", vanguardType);
        Required(errors, "vanguardCategory", vanguardCategory);
        Check(errors, "expenseRatioPercent", ExpenseRatio.Create(expenseRatioPercent, expenseRatioAsOf));
        Check(errors, "vanguardRiskLevel", Suitability.RiskLevel.Create(riskLevel));
        if (minimumInitialInvestmentUsd < 0)
        {
            errors.Add(new FieldError("minimumInitialInvestmentUsd", NegativeMinimumCode, "The minimum investment must not be negative."));
        }

        if (equitySharePercent is { } share)
        {
            if (horizonClass is not (HorizonClass.ConservativeAllocation or HorizonClass.ModerateAllocation))
            {
                errors.Add(new FieldError("equitySharePercent", EquityShareNotAllowedCode, "Only allocation funds have a fixed equity share."));
            }
            else
            {
                Check(errors, "equitySharePercent", EquityShare.Create(share));
            }
        }

        if (horizonClass == HorizonClass.TargetDate && targetYear is null)
        {
            errors.Add(new FieldError("targetYear", TargetYearRequiredCode, "A target-date fund needs a target year."));
        }
        else if (horizonClass != HorizonClass.TargetDate && targetYear is not null)
        {
            errors.Add(new FieldError("targetYear", TargetYearNotAllowedCode, "Only target-date funds have a target year."));
        }

        Url(errors, "profileUrl", profileUrl, PageHosts);
        Url(errors, "literatureUrl", literatureUrl, PageHosts);
        Url(errors, "summaryProspectusUrl", summaryProspectusUrl, new HashSet<string>([ProspectusHost], StringComparer.Ordinal));

        if (errors.Count > 0)
        {
            return new ValidationError(errors);
        }

        return new InstrumentAttributes
        {
            VanguardFundId = vanguardFundId,
            Name = name,
            Vehicle = vehicle,
            AssetClass = assetClass,
            VanguardStyle = vanguardStyle,
            VanguardType = vanguardType,
            VanguardCategory = vanguardCategory,
            ManagementStyle = managementStyle,
            ExpenseRatioPercent = expenseRatioPercent,
            ExpenseRatioAsOf = expenseRatioAsOf,
            RiskLevel = riskLevel,
            MinimumInitialInvestmentUsd = minimumInitialInvestmentUsd,
            InceptionDate = inceptionDate,
            HorizonClass = horizonClass,
            EquitySharePercent = equitySharePercent,
            TargetYear = targetYear,
            ProfileUrl = profileUrl,
            LiteratureUrl = literatureUrl,
            SummaryProspectusUrl = summaryProspectusUrl,
        };
    }

    private static void Check<T>(List<FieldError> errors, string field, Result<T> result)
    {
        if (result.IsFailure)
        {
            errors.Add(new FieldError(field, result.Error.Code, result.Error.Message));
        }
    }

    private static void Required(List<FieldError> errors, string field, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add(new FieldError(field, RequiredCode, "The field is required."));
        }
    }

    private static void Url(List<FieldError> errors, string field, string? value, IReadOnlySet<string> hosts)
    {
        var url = HttpsUrl.Create(value);
        if (url.IsFailure)
        {
            Check(errors, field, url);
        }
        else if (!hosts.Contains(url.Value.Host))
        {
            errors.Add(new FieldError(field, UrlHostNotAllowedCode, "The URL host is not allowed for this field."));
        }
    }
}
