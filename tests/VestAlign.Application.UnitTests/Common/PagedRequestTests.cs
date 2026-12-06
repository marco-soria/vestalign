using VestAlign.Application.Common.Paging;

namespace VestAlign.Application.UnitTests.Common;

public sealed class PagedRequestTests
{
    private static readonly HashSet<string> SortFields = new(["completedAt"], StringComparer.Ordinal);

    [Fact]
    public void Defaults_NoValues_ArePageOneOfTwenty()
    {
        var request = new PagedRequest();

        Assert.Equal((1, 20, 0), (request.Page, request.PageSize, request.Skip));
        Assert.Empty(request.Validate(SortFields));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, 50)]
    [InlineData(PagedRequest.MaxPage, 50)]
    public void Validate_BoundaryValues_AreValid(int page, int pageSize)
    {
        Assert.Empty(new PagedRequest(page, pageSize).Validate(SortFields));
    }

    [Theory]
    [InlineData(0, 20, "page", PagedRequest.PageInvalidCode)]
    [InlineData(-1, 20, "page", PagedRequest.PageInvalidCode)]
    [InlineData(PagedRequest.MaxPage + 1, 20, "page", PagedRequest.PageInvalidCode)]
    [InlineData(1, 0, "pageSize", PagedRequest.PageSizeInvalidCode)]
    [InlineData(1, 51, "pageSize", PagedRequest.PageSizeInvalidCode)]
    public void Validate_OutOfBounds_ReturnsFieldCode(int page, int pageSize, string field, string code)
    {
        var error = Assert.Single(new PagedRequest(page, pageSize).Validate(SortFields));

        Assert.Equal((field, code), (error.Field, error.Code));
    }

    [Theory]
    [InlineData("completedAt")]
    [InlineData("-completedAt")]
    public void Validate_WhitelistedSort_IsValid(string sort)
    {
        Assert.Empty(new PagedRequest(Sort: sort).Validate(SortFields));
    }

    [Theory]
    [InlineData("profile")]
    [InlineData("CompletedAt")]
    [InlineData("--completedAt")]
    [InlineData("")]
    public void Validate_SortNotInWhitelist_ReturnsSortInvalid(string sort)
    {
        var error = Assert.Single(new PagedRequest(Sort: sort).Validate(SortFields));

        Assert.Equal(("sort", PagedRequest.SortInvalidCode), (error.Field, error.Code));
    }

    [Theory]
    [InlineData("completedAt", "completedAt", false)]
    [InlineData("-completedAt", "completedAt", true)]
    public void SortOrderParse_LeadingMinus_IsDescending(string sort, string field, bool descending)
    {
        Assert.Equal(new SortOrder(field, descending), SortOrder.Parse(sort));
    }

    [Fact]
    public void Skip_ThirdPageOfFive_IsTen()
    {
        Assert.Equal(10, new PagedRequest(3, 5).Skip);
    }
}
