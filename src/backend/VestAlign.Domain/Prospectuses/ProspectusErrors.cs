using VestAlign.Domain.Common;

namespace VestAlign.Domain.Prospectuses;

/// <summary>Expected failures of prospectus ingestion and reads. Messages are fixed text, never input values.</summary>
public static class ProspectusErrors
{
    /// <summary>10 MB (VA-AR-002), for a fetched file and an uploaded one.</summary>
    public const int MaxFileBytes = 10 * 1024 * 1024;

    public static readonly Error NotIngested =
        Error.NotFound("Prospectus.NotIngested", "No prospectus has been ingested for this instrument.");

    public static readonly Error SectionNotFound =
        Error.NotFound("Prospectus.SectionNotFound", "The current prospectus has no such section.");

    public static readonly Error FileRequired =
        new("Prospectus.FileRequired", "A PDF file is required in the form field 'file'.", ErrorType.Validation);

    public static readonly Error FileTooLarge =
        Error.ContentTooLarge("Prospectus.FileTooLarge", "The uploaded file is larger than 10 MB.");

    public static readonly Error HostNotAllowed =
        Error.Unprocessable("Prospectus.HostNotAllowed", "The prospectus URL is not on the allowed host.");

    public static readonly Error RedirectRejected =
        Error.Unprocessable("Prospectus.RedirectRejected", "The prospectus source answered with a redirect.");

    public static readonly Error TooLarge =
        Error.Unprocessable("Prospectus.TooLarge", "The prospectus file is larger than 10 MB.");

    public static readonly Error NotPdf = Error.Unprocessable("Prospectus.NotPdf", "The file is not a PDF.");

    public static readonly Error SourceUnavailable =
        Error.Unprocessable("Prospectus.SourceUnavailable", "The prospectus source could not be read.");

    public static readonly Error Unreadable =
        Error.Unprocessable("Prospectus.Unreadable", "No text could be extracted from the PDF.");

    /// <summary>Warning, not a failure: <c>InvestmentObjective</c> or <c>PrincipalRisks</c> was not found.</summary>
    public const string CitationSectionMissing = "Prospectus.CitationSectionMissing";

    /// <summary>Warning, not a failure: a section was cut at <see cref="ProspectusSection.MaxTextLength"/>.</summary>
    public const string SectionTruncated = "Prospectus.SectionTruncated";
}
