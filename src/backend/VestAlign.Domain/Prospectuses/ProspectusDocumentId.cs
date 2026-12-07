namespace VestAlign.Domain.Prospectuses;

public readonly record struct ProspectusDocumentId(Guid Value)
{
    public static ProspectusDocumentId New() => new(Guid.CreateVersion7());
}
