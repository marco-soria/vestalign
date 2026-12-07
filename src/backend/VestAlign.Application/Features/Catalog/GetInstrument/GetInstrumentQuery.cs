using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Catalog.GetInstrument;

public sealed record GetInstrumentQuery(string Ticker) : IQuery<Result<VersionedInstrument>>;
