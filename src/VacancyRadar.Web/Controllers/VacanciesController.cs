using Microsoft.AspNetCore.Mvc;
using VacancyRadar.Application.Services.Vacancies;

namespace VacancyRadar.Web.Controllers;

/// <summary>Vacancies list page with filters and pagination (issue #16).</summary>
public class VacanciesController : Controller
{
    private const int PageSize = VacancyFilter.DefaultPageSize; // 20 per page

    private readonly IVacancyService _vacancies;

    public VacanciesController(IVacancyService vacancies)
    {
        _vacancies = vacancies;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        [FromQuery] string? source,
        [FromQuery] string? skill,
        [FromQuery] int page = 1,
        CancellationToken ct = default)
    {
        var filter = new VacancyFilter { Source = source, Skill = skill, Page = page, PageSize = PageSize };

        var model = new VacanciesIndexViewModel { Filter = filter };

        try
        {
            model.Page = await _vacancies.GetPagedAsync(filter, ct);
            model.Sources = await _vacancies.GetSourcesAsync(ct);
            model.Skills = await _vacancies.GetSkillsAsync(ct);
        }
        catch (Exception)
        {
            // Database may not be running yet — render the page shell instead of an error.
            model.Page = new PagedResult<VacancyListItem>(Array.Empty<VacancyListItem>(), 0, filter.SafePage, PageSize);
        }

        return View(model);
    }
}

/// <summary>Everything the vacancies list view needs.</summary>
public class VacanciesIndexViewModel
{
    public VacancyFilter Filter { get; set; } = new();
    public PagedResult<VacancyListItem> Page { get; set; } =
        new(Array.Empty<VacancyListItem>(), 0, 1, VacancyFilter.DefaultPageSize);
    public IReadOnlyList<string> Sources { get; set; } = Array.Empty<string>();
    public IReadOnlyList<NameCountWithId> Skills { get; set; } = Array.Empty<NameCountWithId>();
}
