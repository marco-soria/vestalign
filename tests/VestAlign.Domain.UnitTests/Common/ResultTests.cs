using VestAlign.Domain.Common;

namespace VestAlign.Domain.UnitTests.Common;

public sealed class ResultTests
{
    private static readonly Error NotFound = Error.NotFound("Test.NotFound", "Not found.");

    [Fact]
    public void Success_NoValue_IsSuccessWithoutError()
    {
        var result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Null(result.Error);
    }

    [Fact]
    public void Failure_WithError_IsFailureCarryingTheError()
    {
        Result result = NotFound;

        Assert.True(result.IsFailure);
        Assert.Same(NotFound, result.Error);
    }

    [Fact]
    public void Failure_NullError_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => Result.Failure(null!));
        Assert.Throws<ArgumentNullException>(() => Result<int>.Failure(null!));
    }

    [Fact]
    public void GenericSuccess_ImplicitFromValue_ExposesValue()
    {
        Result<int> result = 42;

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void GenericFailure_ImplicitFromError_ValueThrows()
    {
        Result<int> result = NotFound;

        Assert.True(result.IsFailure);
        Assert.Same(NotFound, result.Error);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }
}
