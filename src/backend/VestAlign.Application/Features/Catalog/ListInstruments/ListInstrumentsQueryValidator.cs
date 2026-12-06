using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Common;
using VestAlign.Domain.Suitability;

namespace VestAlign.Application.Features.Catalog.ListInstruments;

public sealed class ListInstrumentsQueryValidator : IValidator<ListInstrumentsQuery>
{
    public IReadOnlyList<FieldError> Validate(ListInstrumentsQuery request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var errors = request.Paging.Validate(ListInstrumentsQuery.SortFields).ToList();
        if (request.AssetClass is not null && !Enum.GetNames<AssetClass>().Contains(request.AssetClass, StringComparer.Ordinal))
        {
            errors.Add(new FieldError("assetClass", "Catalog.AssetClassInvalid", "The asset class is not supported."));
        }

        if (request.MaxRiskLevel is { } level && RiskLevel.Create(level).IsFailure)
        {
            errors.Add(new FieldError("maxRiskLevel", RiskLevel.OutOfRange.Code, RiskLevel.OutOfRange.Message));
        }

        return errors;
    }
}
