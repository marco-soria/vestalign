using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;
using VestAlign.Application.Features.Prospectuses;
using VestAlign.Domain.Common;
using VestAlign.Domain.Prospectuses;

namespace VestAlign.Infrastructure.Prospectuses;

/// <summary>
/// Page texts with PdfPig's <see cref="ContentOrderTextExtractor"/>: letters in the order the content stream draws them,
/// with line breaks where the text moves to a new line (reading order for single-column summary prospectuses).
/// </summary>
internal sealed class PdfPigTextExtractor : IPdfTextExtractor
{
    public Result<IReadOnlyList<string>> ExtractPages(byte[] pdf)
    {
        try
        {
            using var document = PdfDocument.Open(pdf);
            return Result<IReadOnlyList<string>>.Success([.. document.GetPages().Select(page => ContentOrderTextExtractor.GetText(page))]);
        }
#pragma warning disable CA1031 // A malformed or encrypted PDF throws many PdfPig exception types; all of them mean "unreadable".
        catch (Exception exception) when (exception is not OutOfMemoryException)
#pragma warning restore CA1031
        {
            return ProspectusErrors.Unreadable;
        }
    }
}
