using System.Collections.Concurrent;
using SearchRobot.Application.RobotExtensions.Common;
using SearchRobot.Application.RobotExtensions.Common.Constants;
using SearchRobot.Application.RobotExtensions.SortQueues.RabbitMq;
using SearchRobot.Domain.Entities;

namespace SearchRobot.Application.RobotExtensions.Selectors;

public class PolitenessSelector : BaseSelector
{
    private int _currentIndex;

    private readonly ConcurrentDictionary<IQueue, DateTime> _lastRequestTimes = new();

    private TimeSpan DelayBetweenRequests { get; set; } = TimeSpan.FromSeconds(1);

    public PolitenessSelector(IQueueFactory queueFactory)
    {
        OutputQueue = queueFactory.CreateSimpleQueue(QueuesConstants.AfterPolitenessQueueName);
    }

    public override async Task<UrlObject?> TryDequeueOnceAsync(CancellationToken cancellationToken)
    {
        var qs = SnapshotQueues();
        var count = qs.Length;
        if (count == 0) return null;

        // Работаем целиком в координатах снимка
        _currentIndex %= count;

        for (int i = 0; i < count; i++)
        {
            var idx = _currentIndex;
            _currentIndex = (idx + 1) % count;

            var queue = qs[idx];

            if (_lastRequestTimes.TryGetValue(queue, out var lastRequestTime))
            {
                var timeSinceLastRequest = DateTime.UtcNow - lastRequestTime;
                if (timeSinceLastRequest < DelayBetweenRequests)
                {   
                    continue;
                }
            }

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(PerQueuePollTimeout);

            try
            {
                var url = await queue.DequeueAsync(cts.Token);
                if (url is null) continue;

                _lastRequestTimes[queue] = DateTime.UtcNow;
                return url;
            }
            catch (OperationCanceledException)
            {
                if (cancellationToken.IsCancellationRequested) throw;
            }
        }

        return null;
    }
}