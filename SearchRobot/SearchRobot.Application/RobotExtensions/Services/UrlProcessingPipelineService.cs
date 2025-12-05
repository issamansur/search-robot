using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SearchRobot.Application.RobotExtensions.Blocks;

namespace SearchRobot.Application.RobotExtensions.Services;

// DI Integration: BackgroundService для запуска конвейера обработки ссылок
// Запускается автоматически при старте приложения и останавливается при завершении
public class UrlProcessingPipelineService : BackgroundService
{
    private readonly PriorityBlock _priorityBlock;
    private readonly PolitenessBlock _politenessBlock;
    private readonly ILogger<UrlProcessingPipelineService> _logger;

    public UrlProcessingPipelineService(
        PriorityBlock priorityBlock,
        PolitenessBlock politenessBlock,
        ILogger<UrlProcessingPipelineService> logger)
    {
        _priorityBlock = priorityBlock;
        _politenessBlock = politenessBlock;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("🚀 URL Processing Pipeline запускается...");

        // Выстраиваем цепочку блоков: PriorityBlock -> PolitenessBlock
        _priorityBlock.AddNext(_politenessBlock);

        _logger.LogInformation("✅ Цепочка блоков выстроена: PriorityBlock -> PolitenessBlock");

        // Запускаем конвейер (StartAsync запустит все блоки последовательно)
        // Каждый блок запустит свои фоновые задачи через TasksExtensions.StartLongRunning
        await _priorityBlock.StartAsync(stoppingToken);

        _logger.LogInformation("✅ URL Processing Pipeline успешно запущен!");

        // Ждем отмены (когда приложение завершается)
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("🛑 URL Processing Pipeline останавливается...");
        return base.StopAsync(cancellationToken);
    }
}
