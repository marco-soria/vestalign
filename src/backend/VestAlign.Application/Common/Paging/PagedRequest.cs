using VestAlign.Domain.Common;

namespace VestAlign.Application.Common.Paging;

/// <summary>
/// A page of a list: <see cref="Page"/> from 1, <see cref="PageSize"/> 1 to 50, <see cref="Sort"/> a whitelisted field,
/// descending with a leading <c>-</c>. Lists order by the sort field, then by id in the same direction, so pages never
/// repeat or skip items.
/// </summary>
public sealed record PagedRequest(int Page = PagedRequest.DefaultPage, int PageSize = PagedRequest.DefaultPageSize, string? Sort = null)
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 50;

    // Keeps Skip within int for every valid page size.
    public const int MaxPage = int.MaxValue / MaxPageSize;

    public const string PageInvalidCode = "Paging.PageInvalid";
    public const string PageSizeInvalidCode = "Paging.PageSizeInvalid";
    public const string SortInvalidCode = "Paging.SortInvalid";

    public int Skip => (Page - 1) * PageSize;

    /// <summary>Checks the bounds and that <see cref="Sort"/>, when given, names a field of <paramref name="sortFields"/>.</summary>
    public IReadOnlyList<FieldError> Validate(IReadOnlySet<string> sortFields)
    {
        ArgumentNullException.ThrowIfNull(sortFields);
        var errors = new List<FieldError>();
        if (Page is < 1 or > MaxPage)
        {
            errors.Add(new FieldError("page", PageInvalidCode, "The page must be 1 or higher."));
        }

        if (PageSize is < 1 or > MaxPageSize)
        {
            errors.Add(new FieldError("pageSize", PageSizeInvalidCode, "The page size must be between 1 and 50."));
        }

        if (Sort is not null && !sortFields.Contains(SortOrder.Parse(Sort).Field))
        {
            errors.Add(new FieldError("sort", SortInvalidCode, "The sort field is not supported."));
        }

        return errors;
    }
}

/// <summary>A parsed sort value: <c>field</c> ascending, <c>-field</c> descending.</summary>
public sealed record SortOrder(string Field, bool Descending)
{
    public static SortOrder Parse(string sort)
    {
        ArgumentNullException.ThrowIfNull(sort);
        return sort.StartsWith('-') ? new SortOrder(sort[1..], true) : new SortOrder(sort, false);
    }
}
