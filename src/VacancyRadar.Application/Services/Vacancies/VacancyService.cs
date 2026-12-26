using Microsoft.EntityFrameworkCore;
using VacancyRadar.Infrastructure;

namespace VacancyRadar.Application.Services.Vacancies;

/// <summary>
/// Read-only queries for the vacancies list page (issue #16):
/// filtering by source/skill + server-side pagination (20 per page).
/// </summary>
public class VacancyService : IVacancyService
{
    private readonly AppDbContext _db;

    public VacancyService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<VacancyListItem>> GetPagedAsync(VacancyFilter filter, CancellationToken ct = default)
    {
        var query = _db.Vacancies.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Source))
        {
            query = query.Where(v => v.Source == filter.Source);
        }

        if (!string.IsNullOrWhiteSpace(filter.Skill))
        {
            // Skill is a many-to-many navigation on Vacancy; match case-insensitively.
            var skill = filter.Skill.Trim().ToLower();
            query = query.Where(v => v.Skills.Any(s => s.Name.ToLower() == skill));
        }

        var totalCount = await query.CountAsync(ct);

        var page = filter.SafePage;
        var pageSize = filter.SafePageSize;

        var items = await query
            .OrderByDescending(v => v.PublishedAt)
            .ThenByDescending(v => v.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(v => new VacancyListItem(
                v.Id,
                v.Title,
                v.Company != null ? v.Company.Name : null,
                v.Source,
                v.SalaryMin,
                v.SalaryMax,
                v.Currency,
                v.PublishedAt,
                v.Url))
            .ToListAsync(ct);

        return new PagedResult<VacancyListItem>(items, totalCount, page, pageSize);
    }

    public async Task<IReadOnlyList<string>> GetSourcesAsync(CancellationToken ct = default)
    {
        return await _db.Vacancies
            .Select(v => v.Source)
            .Distinct()
            .OrderBy(s => s)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<NameCountWithId>> GetSkillsAsync(CancellationToken ct = default)
    {
        var raw = await _db.Skills
            .Select(s => new { Name = s.Name, Count = s.Vacancies.Count })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Name)
            .ToListAsync(ct);

        return raw
            .Select(x => new NameCountWithId(x.Name, x.Count))
            .ToList();
    }
}
