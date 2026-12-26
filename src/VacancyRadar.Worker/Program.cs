using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Quartz;
using Serilog;
using VacancyRadar.Application.Services.Parsers;
using VacancyRadar.Infrastructure;
using VacancyRadar.Infrastructure.Services;
using VacancyRadar.Worker;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .CreateLogger();

try
{
    var builder = Host.CreateApplicationBuilder(args);

    builder.Logging.ClearProviders();
    builder.Logging.AddSerilog(Log.Logger);

    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? "Host=localhost;Port=5432;Database=vacancyradar;Username=postgres;Password=postgres";

    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsAssembly("VacancyRadar.Infrastructure")));

    builder.Services.AddScoped<IVacancySaveService, VacancyRadar.Infrastructure.Services.VacancyService>();

    // Парсеры через HttpClient
    builder.Services.AddHttpClient<IJobParser, RemoteOkParser>(c => c.Timeout = TimeSpan.FromSeconds(20));
    builder.Services.AddHttpClient<IJobParser, JobicyParser>(c => c.Timeout = TimeSpan.FromSeconds(20));
    builder.Services.AddHttpClient<IJobParser, ArbeitnowParser>(c => c.Timeout = TimeSpan.FromSeconds(20));

    // Quartz.NET: запуск каждые 6 часов
    builder.Services.AddQuartz(q =>
    {
        q.ScheduleJob<ParseJobsJob>(trigger => trigger
            .WithIdentity("ParseJobsTrigger", "Parsers")
            .WithCronSchedule("0 0 */6 * * ?"));
    });

    builder.Services.AddQuartzHostedService(options =>
    {
        options.WaitForJobsToComplete = true;
    });

    var host = builder.Build();
    await host.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Worker завершился с фатальной ошибкой");
}
finally
{
    await Log.CloseAndFlushAsync();
}