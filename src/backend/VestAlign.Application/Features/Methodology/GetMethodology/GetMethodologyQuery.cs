using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Methodology.GetMethodology;

/// <summary>The published rules of the current suitability policy, for the public methodology page.</summary>
public sealed record GetMethodologyQuery : IQuery<Result<MethodologyResponse>>;
