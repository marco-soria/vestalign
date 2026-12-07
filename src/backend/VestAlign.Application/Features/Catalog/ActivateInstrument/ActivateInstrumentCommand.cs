using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Catalog.ActivateInstrument;

/// <summary>
/// Make the instrument active. <paramref name="ExpectedVersion"/> is the version the admin read (the ETag without its
/// quotes; null when <c>If-Match</c> is missing). The result is the instrument's version afterwards.
/// </summary>
public sealed record ActivateInstrumentCommand(string Ticker, string? ExpectedVersion) : ICommand<Result<string>>;
