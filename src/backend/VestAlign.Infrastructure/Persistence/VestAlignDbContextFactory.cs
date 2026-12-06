using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Common;

namespace VestAlign.Infrastructure.Persistence;

// Used only by dotnet-ef at design time; the connection string is a placeholder and is never opened.
internal sealed class VestAlignDbContextFactory : IDesignTimeDbContextFactory<VestAlignDbContext>
{
    private const string Placeholder = "Host=localhost;Database=vestalign;Username=design-time";

    public VestAlignDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<VestAlignDbContext>();
        DependencyInjection.ConfigureDbContext(options, Placeholder);
        return new VestAlignDbContext(options.Options, new NoDomainEvents());
    }

    private sealed class NoDomainEvents : IDomainEventDispatcher
    {
        public Task DispatchAsync(IReadOnlyList<IDomainEvent> domainEvents, CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }
}
