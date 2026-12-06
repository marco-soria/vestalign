using VestAlign.Domain.Common;

namespace VestAlign.Domain.UnitTests.Common;

public sealed class ValidationErrorTests
{
    private static readonly FieldError Name = new("name", "Name.Required", "The name is required.");
    private static readonly FieldError Age = new("age", "Age.OutOfRange", "The age is out of range.");

    [Fact]
    public void Constructor_SeveralFieldErrors_KeepsAllInOrderAsOneValidationError()
    {
        var error = new ValidationError([Name, Age]);

        Assert.Equal([Name, Age], error.Errors);
        Assert.Equal(ErrorType.Validation, error.Type);
        Assert.Equal(ValidationError.ValidationCode, error.Code);
    }

    [Fact]
    public void Constructor_NoFieldErrors_Throws()
    {
        Assert.Throws<ArgumentException>(() => new ValidationError([]));
    }

    [Fact]
    public void Equals_SameFieldErrors_AreEqual()
    {
        Assert.Equal(new ValidationError([Name, Age]), new ValidationError([Name, Age]));
        Assert.NotEqual(new ValidationError([Name]), new ValidationError([Name, Age]));
    }
}
