using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Meta.GetMeta;

/// <summary>Public facts about the Api: versions and the educational disclaimer.</summary>
public sealed record GetMetaQuery : IQuery<Result<MetaResponse>>;
