using Microsoft.Extensions.Logging;
using Quartz;
using VacancyRadar.Application.Services.Parsers;
using VacancyRadar.Infrastructure.Services;

namespace VacancyRadar.Worker;

[DisallowConcurrentExecution]
public class ParseJobsJob : IJob
{
    private readonly IEnumerable<IJobParser> _parsers;
    private readonly IVacancySaveService _saveService;
    private readonly ILogger<ParseJobsJob> _logger;

    public ParseJobsJob(
        IEnumerable<IJobParser> parsers,
        IVacancySaveService saveService,
        ILogger<ParseJobsJob> logger)
    {
        _parsers = parsers;
        _saveService = saveService;
        _logger = logger;
    }

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = default)
    {
        var ct = cancellationToken;

        _logger.LogInformation("Запуск задания сбора вакансий. Источников: {Count}", _parsers.Count());

        var totalSaved = 0;

        foreach (var parser in _parsers)
        {
            try
            {
                _logger.LogInformation("Начало сбора из источника {Source}", parser.SourceName);

                var vacancies = await parser.ParseAsync(ct);
                var saved = await _saveService.SaveVacanciesAsync(vacancies, ct);
                totalSaved += saved;

                _logger.LogInformation(
                    "Источник {Source}: получено {Parsed}, сохранено новых {Saved}",
                    parser.SourceName, vacancies.Count, saved);
            }
            catch (Exception ex)
            {
                // FR-5 / NFR-2: сбой одного источника не останавливает остальные.
                _logger.LogError(ex, "Ошибка при обработке источника {Source}", parser.SourceName);
            }
        }

        _logger.LogInformation(
            "Задание сбора завершено. Всего сохранено новых вакансий: {TotalSaved}",
            totalSaved);
    }
}