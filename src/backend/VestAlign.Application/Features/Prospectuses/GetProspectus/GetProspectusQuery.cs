using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Prospectuses.GetProspectus;

public sealed record GetProspectusQuery(string Ticker) : IQuery<Result<ProspectusResponse>>;
