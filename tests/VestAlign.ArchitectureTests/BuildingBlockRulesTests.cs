using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Abstractions.Persistence;
using VestAlign.Domain.Common;
using VestAlign.Infrastructure.Persistence;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using static VestAlign.ArchitectureTests.VestAlignArchitecture;

namespace VestAlign.ArchitectureTests;

// Rules 5-7 (Brief #5): endpoints only send, handlers live in Features and return a Result, and the building blocks
// are never re-implemented in an outer layer.
public sealed class BuildingBlockRulesTests
{
    private const string FeaturesNamespace = "VestAlign.Application.Features.";

    private static readonly Type[] HandlerContracts = [typeof(ICommandHandler<,>), typeof(IQueryHandler<,>)];

    // The mediator itself. IDomainEventDispatcher is a port the unit of work calls, so Infrastructure may implement it.
    private static readonly Type[] MediatorAbstractions =
    [
        typeof(IRequest<>), typeof(ICommand<>), typeof(IQuery<>), typeof(ICommandHandler<,>), typeof(IQueryHandler<,>),
        typeof(IPipelineBehavior<,>), typeof(ISender), typeof(IValidator<>),
    ];

    [Fact]
    public void Endpoints_DoNotDependOnPersistence()
    {
        Check(Types().That().ResideInNamespaceMatching(@"^VestAlign\.Api\.Endpoints(\..*)?$").Should()
            .NotDependOnAny(Types(true).That().Are(typeof(VestAlignDbContext), typeof(IUnitOfWork))
                .Or().HaveNameEndingWith("Repository")
                .Or().HaveNameEndingWith("ReadService"))
            .WithoutRequiringPositiveResults());
    }

    [Fact]
    public void Handlers_LiveInFeaturesAndReturnAResult()
    {
        var violations =
            from type in ApplicationAssembly.GetTypes()
            from contract in type.GetInterfaces()
            where contract.IsGenericType && HandlerContracts.Contains(contract.GetGenericTypeDefinition())
            where type.Namespace?.StartsWith(FeaturesNamespace, StringComparison.Ordinal) != true
                || !typeof(Result).IsAssignableFrom(contract.GetGenericArguments()[1])
            select $"{type.FullName} implements {contract.Name} outside {FeaturesNamespace}* or without a Result response";

        Assert.Empty(violations);
    }

    [Fact]
    public void ApiAndInfrastructure_DoNotImplementResultErrorOrMediatorAbstractions()
    {
        var violations =
            from assembly in new[] { ApiAssembly, InfrastructureAssembly }
            from type in assembly.GetTypes()
            let contracts = type.GetInterfaces().Select(i => i.IsGenericType ? i.GetGenericTypeDefinition() : i)
            where typeof(Result).IsAssignableFrom(type) || typeof(Error).IsAssignableFrom(type)
                || contracts.Any(MediatorAbstractions.Contains)
            select type.FullName;

        Assert.Empty(violations);
    }
}
