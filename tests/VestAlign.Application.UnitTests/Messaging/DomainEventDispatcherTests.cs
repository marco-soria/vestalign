using Microsoft.Extensions.DependencyInjection;
using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Common;

namespace VestAlign.Application.UnitTests.Messaging;

public sealed class DomainEventDispatcherTests
{
    private sealed record Opened(int Number) : IDomainEvent;

    private sealed record Closed(int Number) : IDomainEvent;

    private sealed class Recorder(Journal journal, string name) : IDomainEventHandler<Opened>, IDomainEventHandler<Closed>
    {
        public Task Handle(Opened domainEvent, CancellationToken cancellationToken) => Record($"opened:{domainEvent.Number}");

        public Task Handle(Closed domainEvent, CancellationToken cancellationToken) => Record($"closed:{domainEvent.Number}");

        private Task Record(string what)
        {
            journal.Steps.Add($"{name}:{what}");
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task DispatchAsync_Events_ReachEveryHandlerOfTheirTypeInOrder()
    {
        var journal = new Journal();
        var services = new ServiceCollection().AddApplication();
        services.AddScoped<IDomainEventHandler<Opened>>(_ => new Recorder(journal, "a"));
        services.AddScoped<IDomainEventHandler<Opened>>(_ => new Recorder(journal, "b"));
        services.AddScoped<IDomainEventHandler<Closed>>(_ => new Recorder(journal, "a"));
        await using var provider = services.BuildServiceProvider(validateScopes: true);
        await using var scope = provider.CreateAsyncScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<IDomainEventDispatcher>();

        await dispatcher.DispatchAsync([new Opened(1), new Closed(2)], TestContext.Current.CancellationToken);

        Assert.Equal(["a:opened:1", "b:opened:1", "a:closed:2"], journal.Steps);
    }

    [Fact]
    public async Task DispatchAsync_NoHandler_DoesNothing()
    {
        await using var provider = new ServiceCollection().AddApplication().BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<IDomainEventDispatcher>()
            .DispatchAsync([new Opened(1)], TestContext.Current.CancellationToken);
    }
}
