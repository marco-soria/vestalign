using VestAlign.Domain.Common;

namespace VestAlign.Application.Abstractions.Messaging;

public interface IQueryHandler<in TQuery, TResponse>
    where TQuery : IQuery<TResponse>
    where TResponse : Result
{
    Task<TResponse> Handle(TQuery query, CancellationToken cancellationToken);
}
