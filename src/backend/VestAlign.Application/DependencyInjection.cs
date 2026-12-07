using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Features.Catalog;
using VestAlign.Application.Features.Catalog.ImportCatalog;
using VestAlign.Application.Features.Embeddings.ImportEmbeddingSeed;
using VestAlign.Application.Messaging;

namespace VestAlign.Application;

public static class DependencyInjection
{
    private static readonly Type[] ScannedInterfaces =
    [
        typeof(ICommandHandler<,>), typeof(IQueryHandler<,>), typeof(IValidator<>), typeof(IDomainEventHandler<>),
    ];

    /// <summary>
    /// The mediator, its behaviors (outermost first), the domain event dispatcher and every handler and validator of this
    /// assembly.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<ISender, Sender>();
        services.AddScoped<CatalogImporter>();
        services.AddScoped<EmbeddingSeedImporter>();
        services.AddScoped<InstrumentStateChange>();
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(UnitOfWorkBehavior<,>));

        var registrations =
            from type in typeof(DependencyInjection).Assembly.GetTypes()
            where type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false }
            from contract in type.GetInterfaces()
            where contract.IsGenericType && ScannedInterfaces.Contains(contract.GetGenericTypeDefinition())
            select (contract, type);
        foreach (var (contract, type) in registrations)
        {
            services.AddScoped(contract, type);
        }

        return services;
    }
}
