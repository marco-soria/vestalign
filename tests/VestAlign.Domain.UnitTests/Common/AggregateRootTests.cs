using VestAlign.Domain.Common;

namespace VestAlign.Domain.UnitTests.Common;

public sealed class AggregateRootTests
{
    private sealed record Happened(int Number) : IDomainEvent;

    private sealed class Sample : AggregateRoot
    {
        public void Do(int number) => Raise(new Happened(number));
    }

    [Fact]
    public void Raise_TwoEvents_KeepsThemInOrder()
    {
        var aggregate = new Sample();

        aggregate.Do(1);
        aggregate.Do(2);

        Assert.Equal([new Happened(1), new Happened(2)], aggregate.DomainEvents);
    }

    [Fact]
    public void TakeDomainEvents_AfterRaise_ReturnsEventsAndEmptiesTheList()
    {
        var aggregate = new Sample();
        aggregate.Do(1);

        var taken = aggregate.TakeDomainEvents();

        Assert.Equal([new Happened(1)], taken);
        Assert.Empty(aggregate.DomainEvents);
    }
}
