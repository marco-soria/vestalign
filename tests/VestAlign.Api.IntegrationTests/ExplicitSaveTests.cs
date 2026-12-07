using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Abstractions.Persistence;
using VestAlign.Application.Features.Assessments;
using VestAlign.Domain.Assessments;
using VestAlign.Domain.Common;
using VestAlign.Domain.Suitability;
using VestAlign.Domain.Users;
using VestAlign.Infrastructure.Persistence;
using static VestAlign.Api.IntegrationTests.AssessmentApi;

namespace VestAlign.Api.IntegrationTests;

// ADR-0003 amendment (VA-D-220): a handler that needs the commit outcome may call SaveChanges itself; the UnitOfWork
// behavior then saves again with nothing to write, and domain events are dispatched once. A test-only command raises
// AssessmentCompleted, saves in its handler, and runs through the real pipeline; a counting IUnitOfWork shows both saves.
public sealed class ExplicitSaveTests(PostgresFixture postgres)
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Command_HandlerSavesThenBehaviorSaves_DispatchesDomainEventsOnce()
    {
        var counts = new Counts();
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString, builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton(counts);
            services.AddScoped<IUnitOfWork>(provider =>
                new CountingUnitOfWork(provider.GetRequiredService<VestAlignDbContext>(), counts));
            services.AddScoped<IDomainEventHandler<AssessmentCompleted>, CountingHandler>();
            services.AddScoped<ICommandHandler<SaveInHandlerCommand, Result>, SaveInHandlerCommandHandler>();
        }));
        using var client = await SignedInAsync(factory, _ct);
        var me = await client.GetFromJsonAsync<JsonElement>(new Uri("/api/v1/me", UriKind.Relative), _ct);
        var owner = new UserId(me.GetProperty("userId").GetGuid());

        var (savesBefore, eventsBefore) = (counts.Saves, counts.Events); // provisioning saved through the same counter
        Result result;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            result = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new SaveInHandlerCommand(owner), _ct);
        }

        Assert.True(result.IsSuccess);
        Assert.Equal((2, 1), (counts.Saves - savesBefore, counts.Events - eventsBefore));
    }

    private sealed record SaveInHandlerCommand(UserId Owner) : ICommand<Result>;

    private sealed class SaveInHandlerCommandHandler(IAssessmentRepository assessments, IUnitOfWork unitOfWork, TimeProvider time)
        : ICommandHandler<SaveInHandlerCommand, Result>
    {
        public async Task<Result> Handle(SaveInHandlerCommand command, CancellationToken cancellationToken)
        {
            var policy = SuitabilityPolicies.Current;
            var answers = AnswerSet.Create(policy, policy.Questions.ToDictionary(q => q.Code, q => q.Options[0].Code)).Value;
            assessments.Add(Assessment.Complete(command.Owner, policy, answers, time.GetUtcNow()));
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
    }

    private sealed class Counts
    {
        private int _saves;
        private int _events;

        public int Saves => _saves;

        public int Events => _events;

        public void Saved() => Interlocked.Increment(ref _saves);

        public void Dispatched() => Interlocked.Increment(ref _events);
    }

    private sealed class CountingUnitOfWork(VestAlignDbContext db, Counts counts) : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            counts.Saved();
            return db.SaveChangesAsync(cancellationToken);
        }
    }

    private sealed class CountingHandler(Counts counts) : IDomainEventHandler<AssessmentCompleted>
    {
        public Task Handle(AssessmentCompleted domainEvent, CancellationToken cancellationToken)
        {
            counts.Dispatched();
            return Task.CompletedTask;
        }
    }
}
