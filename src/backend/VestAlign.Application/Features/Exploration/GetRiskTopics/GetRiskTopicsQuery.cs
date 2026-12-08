using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Common;
using VestAlign.Domain.Embeddings;

namespace VestAlign.Application.Features.Exploration.GetRiskTopics;

public sealed record GetRiskTopicsQuery : IQuery<Result<RiskTopicsResponse>>;

public sealed class GetRiskTopicsQueryHandler : IQueryHandler<GetRiskTopicsQuery, Result<RiskTopicsResponse>>
{
    private static readonly RiskTopicsResponse Current = new(RiskTopics.Current.Version, [.. RiskTopics.Current.Topics.Select(t => t.Code)]);

    public Task<Result<RiskTopicsResponse>> Handle(GetRiskTopicsQuery query, CancellationToken cancellationToken) =>
        Task.FromResult<Result<RiskTopicsResponse>>(Current);
}
