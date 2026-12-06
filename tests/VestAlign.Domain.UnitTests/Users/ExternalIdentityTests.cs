using VestAlign.Domain.Users;

namespace VestAlign.Domain.UnitTests.Users;

public sealed class ExternalIdentityTests
{
    private const string Issuer = "https://tenant.ciamlogin.com/00000000-0000-4000-8000-000000000001/v2.0";
    private const string Subject = "00000000-0000-4000-8000-0000000000b1";

    [Fact]
    public void Create_ValidValues_KeepsThem()
    {
        var identity = ExternalIdentity.Create(Issuer, Subject).Value;

        Assert.Equal((Issuer, Subject), (identity.Issuer, identity.Subject));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("https://issuer/ v2")]
    [InlineData("https://issuer/v2\r\n")]
    public void Create_UnusableIssuer_FailsWithIssuerInvalid(string? issuer)
    {
        Assert.Equal(ExternalIdentity.IssuerInvalid, ExternalIdentity.Create(issuer, Subject).Error);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("a\tb")]
    public void Create_UnusableSubject_FailsWithSubjectInvalid(string? subject)
    {
        Assert.Equal(ExternalIdentity.SubjectInvalid, ExternalIdentity.Create(Issuer, subject).Error);
    }

    [Fact]
    public void Create_SubjectLongerThanMax_Fails()
    {
        Assert.True(ExternalIdentity.Create(Issuer, new string('a', ExternalIdentity.MaxLength + 1)).IsFailure);
        Assert.True(ExternalIdentity.Create(Issuer, new string('a', ExternalIdentity.MaxLength)).IsSuccess);
    }

    [Fact]
    public void Equals_SameIssuerAndSubject_AreEqual()
    {
        Assert.Equal(ExternalIdentity.Create(Issuer, Subject).Value, ExternalIdentity.Create(Issuer, Subject).Value);
    }
}
