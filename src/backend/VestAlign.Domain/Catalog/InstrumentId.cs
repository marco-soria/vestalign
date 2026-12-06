namespace VestAlign.Domain.Catalog;

public readonly record struct InstrumentId(Guid Value)
{
    public static InstrumentId New() => new(Guid.CreateVersion7());
}
