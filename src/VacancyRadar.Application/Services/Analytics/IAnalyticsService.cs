namespace VacancyRadar.Application.Services.Analytics;

public interface IAnalyticsService
{
    /// <summary>All numbers/charts shown on the main dashboard page.</summary>
    Task<DashboardData> GetDashboardAsync(int days = 30, int top = 10, CancellationToken ct = default);
}
