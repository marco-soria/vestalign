using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Prospectuses.GetProspectusSection;

/// <summary><paramref name="Kind"/> is a <c>SectionKind</c> name, case-insensitive (e.g. <c>PrincipalRisks</c>).</summary>
public sealed record GetProspectusSectionQuery(string Ticker, string Kind) : IQuery<Result<ProspectusSectionResponse>>;
