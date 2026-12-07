using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Catalog.DeactivateInstrument;

public sealed class DeactivateInstrumentCommandHandler(InstrumentStateChange stateChange)
    : ICommandHandler<DeactivateInstrumentCommand, Result<string>>
{
    public Task<Result<string>> Handle(DeactivateInstrumentCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        return stateChange.ApplyAsync(command.Ticker, command.ExpectedVersion, active: false, cancellationToken);
    }
}
