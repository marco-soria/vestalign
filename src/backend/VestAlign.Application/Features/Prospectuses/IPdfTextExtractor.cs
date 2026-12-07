using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Prospectuses;

public interface IPdfTextExtractor
{
    /// <summary>The text of each page in reading order, or <c>Prospectus.Unreadable</c> when the PDF cannot be parsed.</summary>
    Result<IReadOnlyList<string>> ExtractPages(byte[] pdf);
}
