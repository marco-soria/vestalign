using System.Collections.Concurrent;
using System.Net;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Assessments;
using static VestAlign.Api.IntegrationTests.AssessmentApi;

namespace VestAlign.Api.IntegrationTests;

// VA-D-071: the DbContext dispatches domain events after a successful save, here with the first aggregate that raises
// one. A test-only handler records what it receives and whether the row was already committed.
public sealed class AssessmentEventHookTests(PostgresFixture postgres)
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Submit_Valid_DispatchesAssessmentCompletedOnceAfterTheCommit()
    {
        var recorder = new EventRecorder(postgres.ConnectionString);
        await using var factory = CreateFactory(recorder);
        using var client = await SignedInAsync(factory, _ct);

        var id = (await SubmitCreatedAsync(client, Balanced, _ct)).GetProperty("id").GetGuid();

        var received = Assert.Single(recorder.Received);
        Assert.Equal(id, received.Event.AssessmentId.Value);
        Assert.True(received.RowCommitted);
    }

    [Fact]
    public async Task Submit_Invalid_DispatchesNothing()
    {
        var recorder = new EventRecorder(postgres.ConnectionString);
        await using var factory = CreateFactory(recorder);
        using var client = await SignedInAsync(factory, _ct);

        using var response = await SubmitAsync(client, Answers(Balanced).Take(9), _ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(recorder.Received);
    }

    private VestAlignApiFactory CreateFactory(EventRecorder recorder) =>
        EntraTokens.CreateFactory(postgres.ConnectionString, builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton(recorder);
            services.AddScoped<IDomainEventHandler<AssessmentCompleted>, RecordingHandler>();
        }));

    internal sealed record Received(AssessmentCompleted Event, bool RowCommitted);

    internal sealed class EventRecorder(string connectionString)
    {
        public ConcurrentQueue<Received> Received { get; } = [];

        public string ConnectionString => connectionString;
    }

    private sealed class RecordingHandler(EventRecorder recorder) : IDomainEventHandler<AssessmentCompleted>
    {
        // A separate connection sees the row only once the request's save has committed.
        public async Task Handle(AssessmentCompleted domainEvent, CancellationToken cancellationToken)
        {
            var rows = await TestDatabase.ScalarAsync(
                recorder.ConnectionString,
                $"SELECT count(*) FROM vestalign.assessments WHERE id = '{domainEvent.AssessmentId.Value}'",
                cancellationToken);
            recorder.Received.Enqueue(new Received(domainEvent, rows == 1));
        }
    }
}
