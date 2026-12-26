using Microsoft.EntityFrameworkCore;
using VacancyRadar.Domain.Entities;
using VacancyRadar.Infrastructure;

namespace VacancyRadar.Application.Services.Analytics;

/// <summary>
/// Read-only LINQ analytics over AppDbContext. The SQL side of the team owns the
/// schema/migrations; this service only queries it, so #14 can be layered on later.
/// </summary>
public class AnalyticsService : IAnalyticsService
{
    private readonly AppDbContext _db;

    public AnalyticsService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<DashboardData> GetDashboardAsync(int days = 30, int top = 10, CancellationToken ct = default)
    {
        var since = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-days));

        var totalVacancies = await _db.Vacancies.CountAsync(ct);
        var newToday = await _db.Vacancies.CountAsync(v => v.PublishedAt.Date == DateTime.UtcNow.Date, ct);
        var uniqueCompanies = await _db.Vacancies
            .Where(v => v.CompanyId != null)
            .Select(v => v.CompanyId!.Value)
            .Distinct()
            .CountAsync(ct);
        var uniqueSkills = await _db.Skills.CountAsync(ct);

        // Time series: vacancies published per day for the last `days` days.
        var byDayRaw = await _db.Vacancies
            .Where(v => DateOnly.FromDateTime(v.PublishedAt) >= since)
            .GroupBy(v => v.PublishedAt.Date)
            .Select(g => new { Date = g.Key, Count = g.Count() })
            .OrderBy(x => x.Date)
            .ToListAsync(ct);

        var byDay = byDayRaw
            .Select(x => new VacancyCountByDate(DateOnly.FromDateTime(x.Date), x.Count))
            .ToList();

        var topSkillsSince = DateTime.UtcNow.AddDays(-7);

        var topSkillsRaw = await _db.Vacancies
            .Where(v => v.PublishedAt >= topSkillsSince)
            .SelectMany(v => v.Skills)
            .GroupBy(s => s.Name)
            .Select(g => new { Name = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(top)
            .ToListAsync(ct);

        var topSkills = topSkillsRaw
            .Select(x => new NameCount(x.Name, x.Count))
            .ToList();

        // Average advertised salary (range midpoint) per skill, for the top skills.
        // Midpoint is computed in memory because EF can't translate the coalesce/arithmetic cleanly here.
        var salaryRows = await _db.Skills
            .Where(s => s.Vacancies.Any(v => v.SalaryMin != null || v.SalaryMax != null))
            .Select(s => new
            {
                s.Name,
                Count = s.Vacancies.Count(v => v.SalaryMin != null || v.SalaryMax != null),
                Ranges = s.Vacancies
                    .Where(v => v.SalaryMin != null || v.SalaryMax != null)
                    .Select(v => new { v.SalaryMin, v.SalaryMax })
                    .ToList(),
            })
            .ToListAsync(ct);

        var avgSalaryBySkill = salaryRows
            .Select(r =>
            {
                var mids = r.Ranges
                    .Select(x => x.SalaryMin.HasValue && x.SalaryMax.HasValue
                        ? (x.SalaryMin.Value + x.SalaryMax.Value) / 2m
                        : x.SalaryMin ?? x.SalaryMax!.Value)
                    .ToList();
                return new SkillAvgSalary(r.Name, Math.Round(mids.Average(), 0), r.Count);
            })
            .OrderByDescending(x => x.AvgSalary)
            .Take(top)
            .ToList();

        var topCompaniesRaw = await _db.Companies
            .Where(c => c.Vacancies.Count > 0)
            .Select(c => new { Name = c.Name, Count = c.Vacancies.Count })
            .OrderByDescending(x => x.Count)
            .Take(top)
            .ToListAsync(ct);

        var topCompanies = topCompaniesRaw
            .Select(x => new NameCount(x.Name, x.Count))
            .ToList();

        var topLocations = (await _db.Vacancies
            .Where(v => v.Location != null && v.Location != "")
            .GroupBy(v => v.Location!)
            .Select(g => new { Name = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(top)
            .ToListAsync(ct))
            .Select(x => new NameCount(x.Name, x.Count))
            .ToList();

        var bySource = (await _db.Vacancies
            .GroupBy(v => v.Source)
            .Select(g => new { Name = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToListAsync(ct))
            .Select(x => new NameCount(x.Name, x.Count))
            .ToList();

        var salaries = await GetSalaryStatsAsync(ct);

        return new DashboardData(
            totalVacancies,
            newToday,
            uniqueCompanies,
            uniqueSkills,
            byDay,
            topSkills,
            avgSalaryBySkill,
            topCompanies,
            topLocations,
            bySource,
            salaries);
    }

    private async Task<SalaryStats> GetSalaryStatsAsync(CancellationToken ct)
    {
        // Midpoint of the advertised range, one value per vacancy.
        var ranges = await _db.Vacancies
            .Where(v => v.SalaryMin != null || v.SalaryMax != null)
            .Select(v => new { v.SalaryMin, v.SalaryMax })
            .ToListAsync(ct);

        var midpoints = ranges
            .Select(r => r.SalaryMin.HasValue && r.SalaryMax.HasValue
                ? (r.SalaryMin.Value + r.SalaryMax.Value) / 2m
                : r.SalaryMin ?? r.SalaryMax!.Value)
            .OrderBy(x => x)
            .ToList();

        if (midpoints.Count == 0)
            return new SalaryStats(0, null, null, null, null);

        var avg = midpoints.Average();
        var median = midpoints.Count % 2 == 1
            ? midpoints[midpoints.Count / 2]
            : (midpoints[midpoints.Count / 2 - 1] + midpoints[midpoints.Count / 2]) / 2m;

        return new SalaryStats(
            midpoints.Count,
            Math.Round(avg, 2),
            Math.Round(median, 2),
            midpoints.Min(),
            midpoints.Max());
    }
}
