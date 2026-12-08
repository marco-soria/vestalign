using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Testing;
using VestAlign.Application.Abstractions.Authentication;
using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Abstractions.Persistence;
using VestAlign.Application.Features.Assessments;
using VestAlign.Application.Features.Catalog;
using VestAlign.Application.Features.Embeddings;
using VestAlign.Application.Features.Exploration;
using VestAlign.Application.Features.Prospectuses;
using VestAlign.Application.Features.Recommendations;
using VestAlign.Application.Features.Users;
using VestAlign.Application.Messaging;
using VestAlign.Application.UnitTests.Features.Assessments;
using VestAlign.Application.UnitTests.Features.Catalog;
using VestAlign.Application.UnitTests.Features.Embeddings;
using VestAlign.Application.UnitTests.Features.Exploration;
using VestAlign.Application.UnitTests.Features.Prospectuses;
using VestAlign.Application.UnitTests.Features.Recommendations;
using VestAlign.Application.UnitTests.Features.Users;
using VestAlign.Domain.Common;

namespace VestAlign.Application.UnitTests.Messaging;

public sealed class SenderTests : IDisposable
{
    private readonly Journal _journal = new();
    private readonly FakeUnitOfWork _unitOfWork;
    private readonly ServiceProvider _services;
    private readonly AsyncServiceScope _scope;
    private readonly ISender _sender;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public SenderTests()
    {
        _unitOfWork = new FakeUnitOfWork(_journal);
        var services = new ServiceCollection().AddApplication().AddFakeLogging();
        services.AddSingleton(_journal);
        services.AddSingleton<IUnitOfWork>(_unitOfWork);
        // Ports of the real handlers AddApplication scans; ValidateOnBuild needs every one of them.
        services.AddSingleton<ICurrentUser>(new FakeCurrentUser(null));
        services.AddSingleton<IUserRepository>(new FakeUserRepository());
        services.AddSingleton<IUserReadService>(new FakeUserReadService(null));
        services.AddSingleton<IAssessmentRepository>(new FakeAssessmentRepository());
        services.AddSingleton<IAssessmentReadService>(new FakeAssessmentReadService());
        services.AddSingleton<IInstrumentRepository>(new FakeInstrumentRepository());
        services.AddSingleton<ICatalogSnapshotRepository>(new FakeCatalogSnapshotRepository());
        services.AddSingleton<ICatalogReadService>(new FakeCatalogReadService(null));
        services.AddSingleton<ICatalogCache>(new FakeCatalogCache());
        services.AddSingleton<IProspectusRepository>(new FakeProspectusRepository());
        services.AddSingleton<IProspectusReadService>(new FakeProspectusReadService());
        services.AddSingleton<IProspectusFetcher>(new FakeProspectusFetcher());
        services.AddSingleton<IPdfTextExtractor>(new FakePdfTextExtractor());
        services.AddSingleton<IEmbeddingSeedRepository>(new FakeEmbeddingSeedRepository());
        services.AddSingleton<IUsableChunkCache>(new FakeUsableChunkCache());
        services.AddSingleton<IExplorationQueries>(new FakeExplorationQueries());
        var recommendations = new FakeRecommendations();
        services.AddSingleton<IRecommendationRepository>(recommendations);
        services.AddSingleton<IRecommendationReadService>(recommendations);
        services.AddScoped<IQueryHandler<Echo, Result<string>>, EchoHandler>();
        services.AddScoped<ICommandHandler<Rename, Result>, RenameHandler>();
        services.AddScoped<IValidator<Echo>>(sp => new RequiredValidator(_journal, "First.Required"));
        services.AddScoped<IValidator<Echo>>(sp => new RequiredValidator(_journal, "Second.Required"));
        services.AddScoped<IValidator<Rename>>(sp => new RequiredValidator(_journal, "First.Required"));
        _services = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        _scope = _services.CreateAsyncScope();
        _sender = _scope.ServiceProvider.GetRequiredService<ISender>();
    }

    public void Dispose()
    {
        _scope.Dispose();
        _services.Dispose();
    }

    [Fact]
    public async Task Send_Query_ReturnsItsHandlersResult()
    {
        var result = await _sender.Send(new Echo("a"), _ct);

        Assert.Equal("echo:a", result.Value);
    }

    [Fact]
    public async Task Send_Command_ReturnsItsHandlersResult()
    {
        var result = await _sender.Send(new Rename("a", Fail: true), _ct);

        Assert.Same(RenameHandler.Taken, result.Error);
    }

    [Fact]
    public async Task Send_NoHandlerRegistered_Throws()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => _sender.Send(new Unhandled(), _ct));
    }

    [Fact]
    public void AddApplication_Behaviors_RegisteredLoggingThenValidationThenUnitOfWork()
    {
        var behaviors = new ServiceCollection().AddApplication()
            .Where(descriptor => descriptor.ServiceType == typeof(IPipelineBehavior<,>))
            .Select(descriptor => descriptor.ImplementationType);

        Assert.Equal([typeof(LoggingBehavior<,>), typeof(ValidationBehavior<,>), typeof(UnitOfWorkBehavior<,>)], behaviors);
    }

    [Fact]
    public async Task Send_ValidCommand_RunsValidationThenHandlerThenSaveThenLogs()
    {
        await _sender.Send(new Rename("a"), _ct);

        Assert.Equal(["validator:First.Required", "handler", "save"], _journal.Steps);
        // The logging behavior is outermost: its single record is written after the save returned.
        Assert.Equal(1, _services.GetFakeLogCollector().Count);
    }

    [Fact]
    public async Task Send_InvalidQuery_ShortCircuitsWithEveryFieldErrorAndNoHandlerOrSave()
    {
        var result = await _sender.Send(new Echo(""), _ct);

        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(["First.Required", "Second.Required"], error.Errors.Select(e => e.Code));
        Assert.Equal(["validator:First.Required", "validator:Second.Required"], _journal.Steps);
        Assert.Equal(0, _unitOfWork.Saves);
    }

    [Fact]
    public async Task Send_InvalidCommand_NeverCallsHandlerNorSaveChanges()
    {
        var result = await _sender.Send(new Rename(""), _ct);

        Assert.IsType<ValidationError>(result.Error);
        Assert.DoesNotContain("handler", _journal.Steps);
        Assert.Equal(0, _unitOfWork.Saves);
    }

    [Fact]
    public async Task Send_SuccessfulQuery_DoesNotSave()
    {
        await _sender.Send(new Echo("a"), _ct);

        Assert.Equal(0, _unitOfWork.Saves);
    }

    [Fact]
    public async Task Send_FailedCommand_DoesNotSave()
    {
        await _sender.Send(new Rename("a", Fail: true), _ct);

        Assert.Equal(0, _unitOfWork.Saves);
    }

    [Fact]
    public async Task Send_SuccessfulCommand_SavesOnce()
    {
        await _sender.Send(new Rename("a"), _ct);

        Assert.Equal(1, _unitOfWork.Saves);
    }

    [Fact]
    public async Task Send_Any_LogsRequestNameAndOutcomeButNeverThePayload()
    {
        await _sender.Send(new Echo("top-secret-answer"), _ct);
        await _sender.Send(new Rename("a", Fail: true), _ct);

        var records = _services.GetFakeLogCollector().GetSnapshot();
        Assert.Collection(records,
            record => Assert.Matches(@"^Handled Echo in \d+ ms: Success$", record.Message),
            record => Assert.Matches(@"^Handled Rename in \d+ ms: Rename\.Taken$", record.Message));
        Assert.All(records, record => Assert.DoesNotContain("top-secret-answer", record.Message, StringComparison.Ordinal));
        Assert.All(records, record => Assert.DoesNotContain(
            record.StructuredState!, pair => pair.Value?.Contains("top-secret-answer", StringComparison.Ordinal) == true));
    }
}
