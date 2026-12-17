namespace VacancyRadar.Application.Services.Analytics;

/// <summary>Point on a time series: date + number of vacancies published on that day.</summary>
public record VacancyCountByDate(DateOnly Date, int Count);

/// <summary>Aggregated salary statistics for the dashboard cards.</summary>
public record SalaryStats(int WithSalary, decimal? AvgSalary, decimal? MedianSalary, decimal? MinSalary, decimal? MaxSalary);

/// <summary>Top-N grouping row (skill / company / location / source).</summary>
public record NameCount(string Name, int Count);

/// <summary>Skill + average advertised salary (midpoint of the range), for the salary-by-skill chart.</summary>
public record SkillAvgSalary(string Name, decimal AvgSalary, int Count);

/// <summary>Everything the main dashboard page needs in one round trip.</summary>
public record DashboardData(
    int TotalVacancies,
    int NewToday,
    int UniqueCompanies,
    int UniqueSkills,
    IReadOnlyList<VacancyCountByDate> ByDay,
    IReadOnlyList<NameCount> TopSkills,
    IReadOnlyList<SkillAvgSalary> AvgSalaryBySkill,
    IReadOnlyList<NameCount> TopCompanies,
    IReadOnlyList<NameCount> TopLocations,
    IReadOnlyList<NameCount> BySource,
    SalaryStats Salaries);
