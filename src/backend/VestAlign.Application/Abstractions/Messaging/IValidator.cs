using VestAlign.Domain.Common;

namespace VestAlign.Application.Abstractions.Messaging;

/// <summary>Checks a request before its handler runs; an empty list means valid (VA-D-003, no validation library).</summary>
public interface IValidator<in TRequest>
{
    IReadOnlyList<FieldError> Validate(TRequest request);
}
