namespace VacancyRadar.Application.Services.Vacancies;

/// <summary>One row in the vacancies table (issue #16).</summary>
public record VacancyListItem(
    int Id,
    string Title,
    string? CompanyName,
    string Source,
    decimal? SalaryMin,
    decimal? SalaryMax,
    string? Currency,
    DateTime PublishedAt,
    string Url);

/// <summary>A single page of filtered vacancies plus paging metadata.</summary>
public record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize)
{
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling(TotalCount / (double)PageSize) : 0;
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
}

/// <summary>Filter/sort state for the vacancies list page. Bound from the query string.</summary>
public class VacancyFilter
{
    public const int DefaultPageSize = 20;

    public string? Source { get; set; }
    public string? Skill { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = DefaultPageSize;

    /// <summary>Clamp user-supplied paging values to sane bounds.</summary>
    public int SafePage => Page < 1 ? 1 : Page;
    public int SafePageSize => PageSize is < 1 or > 100 ? DefaultPageSize : PageSize;
}
