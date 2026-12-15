using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VacancyRadar.Application.Services.Analytics;
using VacancyRadar.Web.Models;

namespace VacancyRadar.Web.Controllers;

public class HomeController : Controller
{
    private readonly IAnalyticsService _analytics;

    public HomeController(IAnalyticsService analytics)
    {
        _analytics = analytics;
    }

    /// <summary>Main dashboard page (issue #15): stat cards + Chart.js charts.</summary>
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        try
        {
            var data = await _analytics.GetDashboardAsync(days: 30, top: 10, ct);
            return View(data);
        }
        catch (Exception)
        {
            // Database may not be running yet (docker-compose is owned by the DB teammate).
            // Show the dashboard shell with empty charts instead of an error page.
            return View(EmptyDashboard());
        }
    }

    private static DashboardData EmptyDashboard() =>
        new(0, 0, 0, 0,
            Array.Empty<VacancyCountByDate>(),
            Array.Empty<NameCount>(),
            Array.Empty<SkillAvgSalary>(),
            Array.Empty<NameCount>(),
            Array.Empty<NameCount>(),
            Array.Empty<NameCount>(),
            new SalaryStats(0, null, null, null, null));

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
