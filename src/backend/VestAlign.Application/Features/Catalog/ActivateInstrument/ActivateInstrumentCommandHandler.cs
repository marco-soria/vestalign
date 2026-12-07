using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Catalog.ActivateInstrument;

public sealed class ActivateInstrumentCommandHandler(InstrumentStateChange stateChange)
    : ICommandHandler<ActivateInstrumentCommand, Result<string>>
{
    public Task<Result<string>> Handle(ActivateInstrumentCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        return stateChange.ApplyAsync(command.Ticker, command.ExpectedVersion, active: true, cancellationToken);
    }
}
