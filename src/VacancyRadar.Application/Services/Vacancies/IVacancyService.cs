namespace VacancyRadar.Application.Services.Vacancies;

public interface IVacancyService
{
    /// <summary>
    /// Paginated vacancy list with optional filters by source and skill (issue #16).
    /// Newest first.
    /// </summary>
    Task<PagedResult<VacancyListItem>> GetPagedAsync(VacancyFilter filter, CancellationToken ct = default);

    /// <summary>Distinct sources present in the database (for the source filter dropdown).</summary>
    Task<IReadOnlyList<string>> GetSourcesAsync(CancellationToken ct = default);

    /// <summary>Skill names with vacancy counts (for the skill filter dropdown).</summary>
    Task<IReadOnlyList<NameCountWithId>> GetSkillsAsync(CancellationToken ct = default);
}

/// <summary>Skill name + number of vacancies, used to populate the skill filter dropdown.</summary>
public record NameCountWithId(string Name, int Count);
