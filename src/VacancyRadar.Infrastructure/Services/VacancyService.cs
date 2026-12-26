using Microsoft.EntityFrameworkCore;
using VacancyRadar.Domain.Entities;
using VacancyRadar.Domain.Services;

namespace VacancyRadar.Infrastructure.Services;

public interface IVacancySaveService
{
    Task<int> SaveVacanciesAsync(IEnumerable<Vacancy> vacancies, CancellationToken ct = default);
}

public class VacancyService : IVacancySaveService
{
    private readonly AppDbContext _db;

    public VacancyService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<int> SaveVacanciesAsync(
        IEnumerable<Vacancy> vacancies,
        CancellationToken ct = default)
    {
        var unique = vacancies
            .Where(v => !string.IsNullOrWhiteSpace(v.Source)
                     && !string.IsNullOrWhiteSpace(v.ExternalId))
            .GroupBy(v => new { v.Source, v.ExternalId })
            .Select(g => g.First())
            .ToList();

        var existingKeys = (await _db.Vacancies
            .Select(v => new { v.Source, v.ExternalId })
            .ToListAsync(ct))
            .Select(x => (x.Source, x.ExternalId))
            .ToHashSet();

        var toSave = unique
            .Where(v => !existingKeys.Contains((v.Source, v.ExternalId)))
            .ToList();

        if (toSave.Count == 0)
            return 0;

        var companyNames = toSave
            .Where(v => v.Company != null && !string.IsNullOrWhiteSpace(v.Company.Name))
            .Select(v => v.Company!.Name.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var companyLower = companyNames.Select(n => n.ToLower()).ToList();

        var companies = await _db.Companies
            .Where(c => companyLower.Contains(c.Name.ToLower()))
            .ToListAsync(ct);

        var companyByName = companies
            .ToDictionary(c => c.Name.Trim(), StringComparer.OrdinalIgnoreCase);

        var skillNamesPerVacancy = toSave.ToDictionary(
            v => v,
            v => SkillExtractor.Extract(v.Description)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList());

        var skillLower = skillNamesPerVacancy.Values
            .SelectMany(x => x)
            .Select(s => s.ToLower())
            .Distinct()
            .ToList();

        var skills = await _db.Skills
            .Where(s => skillLower.Contains(s.Name.ToLower()))
            .ToListAsync(ct);

        var skillByName = skills
            .ToDictionary(s => s.Name, StringComparer.OrdinalIgnoreCase);

        foreach (var v in toSave)
        {
            if (v.Company != null && !string.IsNullOrWhiteSpace(v.Company.Name))
            {
                var name = v.Company.Name.Trim();

                if (!companyByName.TryGetValue(name, out var company))
                {
                    company = new Company
                    {
                        Name = name,
                        Url = v.Company.Url
                    };
                    companyByName[name] = company;
                    _db.Companies.Add(company);
                }

                v.Company = company;
            }

            v.Skills = new List<Skill>();

            foreach (var skillName in skillNamesPerVacancy[v])
            {
                if (!skillByName.TryGetValue(skillName, out var skill))
                {
                    skill = new Skill { Name = skillName };
                    skillByName[skillName] = skill;
                    _db.Skills.Add(skill);
                }

                v.Skills.Add(skill);
            }

            _db.Vacancies.Add(v);
        }

        return await _db.SaveChangesAsync(ct);
    }
}