using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;

namespace SearchRobot.Application.RobotExtensions.Common.Resilience;

/// <summary>
/// Политики устойчивости для операций с очередями и внешними сервисами.
/// </summary>
public static class ResiliencePolicies
{
    /// <summary>
    /// Retry policy для операций с RabbitMQ.
    /// Повторяет операцию до 3 раз с экспоненциальной задержкой.
    /// </summary>
    public static ResiliencePipeline CreateRabbitMqRetryPipeline(ILogger logger)
    {
        return new ResiliencePipelineBuilder()
            .AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = 3,
                Delay = TimeSpan.FromSeconds(1),
                BackoffType = DelayBackoffType.Exponential,
                OnRetry = args =>
                {
                    logger.LogWarning(
                        args.Outcome.Exception,
                        "RabbitMQ operation failed. Attempt {Attempt} of {MaxAttempts}. Retrying in {Delay}ms...",
                        args.AttemptNumber + 1,
                        3,
                        args.RetryDelay.TotalMilliseconds
                    );
                    return ValueTask.CompletedTask;
                }
            })
            .Build();
    }

    /// <summary>
    /// Retry policy для операций с базой данных.
    /// Повторяет операцию до 5 раз с экспоненциальной задержкой.
    /// </summary>
    public static ResiliencePipeline CreateDatabaseRetryPipeline(ILogger logger)
    {
        return new ResiliencePipelineBuilder()
            .AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = 5,
                Delay = TimeSpan.FromMilliseconds(500),
                BackoffType = DelayBackoffType.Exponential,
                OnRetry = args =>
                {
                    logger.LogWarning(
                        args.Outcome.Exception,
                        "Database operation failed. Attempt {Attempt} of {MaxAttempts}. Retrying in {Delay}ms...",
                        args.AttemptNumber + 1,
                        5,
                        args.RetryDelay.TotalMilliseconds
                    );
                    return ValueTask.CompletedTask;
                }
            })
            .Build();
    }

    /// <summary>
    /// Простой retry без логирования.
    /// </summary>
    public static ResiliencePipeline CreateSimpleRetryPipeline(int maxRetries = 3)
    {
        return new ResiliencePipelineBuilder()
            .AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = maxRetries,
                Delay = TimeSpan.FromSeconds(1),
                BackoffType = DelayBackoffType.Exponential
            })
            .Build();
    }
}
