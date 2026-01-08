using Microsoft.Extensions.DependencyInjection;
using SearchRobot.Application.RobotExtensions.Blocks;
using SearchRobot.Application.RobotExtensions.Routers;
using SearchRobot.Application.RobotExtensions.ScanFrontiers;
using SearchRobot.Application.RobotExtensions.Selectors;
using SearchRobot.Application.RobotExtensions.Services;
using SearchRobot.Application.RobotExtensions.SortQueues.RabbitMq;

namespace SearchRobot.Application.RobotExtensions;

public static class DependencyInjection
{
    // DI Integration: Регистрация всех компонентов конвейера обработки ссылок
    public static IServiceCollection AddRobotExtensions(this IServiceCollection services)
    {
        // Фабрика очередей (Singleton, так как создает легковесные объекты)
        services.AddSingleton<IQueueFactory, QueueFactory>();

        // Роутеры (Singleton, так как не содержат состояния)
        services.AddSingleton<PriorityRouter>();
        services.AddSingleton<PolitenessRouter>();

        // Селекторы (Singleton, содержат внутреннее состояние - список очередей)
        services.AddSingleton<PrioritySelector>();
        services.AddSingleton<PolitenessSelector>();

        // Блоки конвейера (Singleton, управляют фоновыми задачами)
        services.AddSingleton<PriorityBlock>();
        services.AddSingleton<PolitenessBlock>();

        // BackgroundService для автоматического запуска конвейера
        services.AddHostedService<UrlProcessingPipelineService>();

        // Фасад для удобной работы со Scan Frontier
        services.AddSingleton<ScanFrontier>();

        return services;
    }
}