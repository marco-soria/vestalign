using VestAlign.Domain.Common;

namespace VestAlign.Domain.UnitTests.Common;

public sealed class ErrorTests
{
    [Fact]
    public void Equals_SameCodeMessageAndType_AreEqual()
    {
        Assert.Equal(Error.Conflict("A.B", "Text."), new Error("A.B", "Text.", ErrorType.Conflict));
    }

    [Fact]
    public void Equals_DifferentType_AreNotEqual()
    {
        Assert.NotEqual(Error.Conflict("A.B", "Text."), Error.NotFound("A.B", "Text."));
    }

    [Theory]
    [InlineData(ErrorType.NotFound)]
    [InlineData(ErrorType.Conflict)]
    [InlineData(ErrorType.Unauthorized)]
    [InlineData(ErrorType.Forbidden)]
    [InlineData(ErrorType.PreconditionFailed)]
    [InlineData(ErrorType.PreconditionRequired)]
    [InlineData(ErrorType.Unprocessable)]
    [InlineData(ErrorType.ContentTooLarge)]
    public void Factory_EachType_SetsThatType(ErrorType type)
    {
        var error = type switch
        {
            ErrorType.NotFound => Error.NotFound("A.B", "Text."),
            ErrorType.Conflict => Error.Conflict("A.B", "Text."),
            ErrorType.Unauthorized => Error.Unauthorized("A.B", "Text."),
            ErrorType.Forbidden => Error.Forbidden("A.B", "Text."),
            ErrorType.PreconditionFailed => Error.PreconditionFailed("A.B", "Text."),
            ErrorType.Unprocessable => Error.Unprocessable("A.B", "Text."),
            ErrorType.ContentTooLarge => Error.ContentTooLarge("A.B", "Text."),
            _ => Error.PreconditionRequired("A.B", "Text."),
        };

        Assert.Equal(type, error.Type);
    }
}
