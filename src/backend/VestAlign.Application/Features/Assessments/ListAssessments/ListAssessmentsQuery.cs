using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Common.Paging;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Assessments.ListAssessments;

public sealed record ListAssessmentsQuery(PagedRequest Paging) : IQuery<Result<PagedResponse<AssessmentSummary>>>
{
    public const string CompletedAt = "completedAt";

    /// <summary>Newest first.</summary>
    public const string DefaultSort = "-" + CompletedAt;

    public static readonly IReadOnlySet<string> SortFields = new HashSet<string>([CompletedAt], StringComparer.Ordinal);
}
