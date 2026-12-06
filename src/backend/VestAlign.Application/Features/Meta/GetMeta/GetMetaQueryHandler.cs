using System.Reflection;
using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Common;
using VestAlign.Domain.Suitability;

namespace VestAlign.Application.Features.Meta.GetMeta;

public sealed class GetMetaQueryHandler : IQueryHandler<GetMetaQuery, Result<MetaResponse>>
{
    public const string ApiVersion = "v1";

    // Every backend assembly gets the same informational version from the build.
    private static readonly string BuildVersion = typeof(GetMetaQueryHandler).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";

    public Task<Result<MetaResponse>> Handle(GetMetaQuery query, CancellationToken cancellationToken) =>
        Task.FromResult<Result<MetaResponse>>(new MetaResponse(ApiVersion, BuildVersion, Disclaimer.Text, SuitabilityPolicies.Current.Version));
}
