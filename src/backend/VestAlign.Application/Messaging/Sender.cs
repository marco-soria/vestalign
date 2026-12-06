using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Messaging;

/// <summary>
/// The mediator (ADR-0003). One closed dispatcher per request type, built once with <c>MakeGenericType</c> and cached;
/// no runtime code generation.
/// </summary>
public sealed class Sender(IServiceProvider services) : ISender
{
    private static readonly ConcurrentDictionary<Type, object> Dispatchers = new();

    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        where TResponse : Result
    {
        ArgumentNullException.ThrowIfNull(request);
        var dispatcher = (RequestDispatcher<TResponse>)Dispatchers.GetOrAdd(
            request.GetType(), static (requestType, responseType) => CreateDispatcher(requestType, responseType), typeof(TResponse));
        return dispatcher.Handle(request, services, cancellationToken);
    }

    private static object CreateDispatcher(Type requestType, Type responseType)
    {
        var open =
            typeof(ICommand<>).MakeGenericType(responseType).IsAssignableFrom(requestType) ? typeof(CommandDispatcher<,>)
            : typeof(IQuery<>).MakeGenericType(responseType).IsAssignableFrom(requestType) ? typeof(QueryDispatcher<,>)
            : throw new InvalidOperationException($"{requestType.Name} must implement ICommand<> or IQuery<>.");
        return Activator.CreateInstance(open.MakeGenericType(requestType, responseType))!;
    }

    private abstract class RequestDispatcher<TResponse>
        where TResponse : Result
    {
        public abstract Task<TResponse> Handle(object request, IServiceProvider services, CancellationToken cancellationToken);

        // Behaviors are folded from the last registered to the first, so the first registered runs outermost.
        protected static Task<TResponse> Run<TRequest>(
            TRequest request, PipelineStep<TResponse> handler, IServiceProvider services, CancellationToken cancellationToken)
            where TRequest : IRequest<TResponse>
        {
            var nextStep = handler;
            foreach (var behavior in services.GetServices<IPipelineBehavior<TRequest, TResponse>>().Reverse())
            {
                var inner = nextStep;
                nextStep = token => behavior.Handle(request, inner, token);
            }

            return nextStep(cancellationToken);
        }
    }

    private sealed class CommandDispatcher<TCommand, TResponse> : RequestDispatcher<TResponse>
        where TCommand : ICommand<TResponse>
        where TResponse : Result
    {
        public override Task<TResponse> Handle(object request, IServiceProvider services, CancellationToken cancellationToken)
        {
            var command = (TCommand)request;
            var handler = services.GetRequiredService<ICommandHandler<TCommand, TResponse>>();
            return Run(command, token => handler.Handle(command, token), services, cancellationToken);
        }
    }

    private sealed class QueryDispatcher<TQuery, TResponse> : RequestDispatcher<TResponse>
        where TQuery : IQuery<TResponse>
        where TResponse : Result
    {
        public override Task<TResponse> Handle(object request, IServiceProvider services, CancellationToken cancellationToken)
        {
            var query = (TQuery)request;
            var handler = services.GetRequiredService<IQueryHandler<TQuery, TResponse>>();
            return Run(query, token => handler.Handle(query, token), services, cancellationToken);
        }
    }
}
