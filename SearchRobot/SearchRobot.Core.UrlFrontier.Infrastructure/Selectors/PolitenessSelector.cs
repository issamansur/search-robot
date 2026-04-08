using System.Collections.Concurrent;
using SearchRobot.Core.Common.Entities;
using SearchRobot.Core.UrlFrontier.Abstractions.Queues;
using SearchRobot.Core.UrlFrontier.Abstractions.Selectors;

namespace SearchRobot.Core.UrlFrontier.Infrastructure.Selectors;

public class PolitenessSelector : BaseSelector<UrlObject>
{
    private int _currentIndex;

    private readonly ConcurrentDictionary<IQueue<UrlObject>, SemaphoreSlim> _queueLocks = new();
    private readonly ConcurrentDictionary<IQueue<UrlObject>, DateTime> _lastRequestTimes = new();

    public TimeSpan DelayBetweenRequests => TimeSpan.FromSeconds(1);

    public override async Task<UrlObject?> TryDequeueOnceAsync(CancellationToken cancellationToken)
    {
        var qs = SnapshotQueues();
        var count = qs.Length;
        if (count == 0) return null;

        // Работаем целиком в координатах снимка
        var startIndex = Interlocked.Increment(ref _currentIndex) % count;

        for (var i = 0; i < count; i++)
        {
            var idx = (startIndex + i) % count;
            var queue = qs[idx];

            var semaphore = _queueLocks.GetOrAdd(queue, _ => new SemaphoreSlim(1, 1));

            // Используем неблокирующую попытку захвата
            if (!await semaphore.WaitAsync(0, cancellationToken))
            {
                // Очередь занята другим потоком, пропускаем
                continue;
            }

            try
            {
                // Проверяем время под блокировкой
                if (_lastRequestTimes.TryGetValue(queue, out var lastRequest))
                {
                    var timeSinceLastRequest = DateTime.UtcNow - lastRequest;
                    if (timeSinceLastRequest < DelayBetweenRequests)
                    {
                        // Еще рано обращаться к этому домену, пропускаем
                        continue;
                    }
                }

                var url = await queue.DequeueAsync(cancellationToken);
                if (url is null) continue;

                _lastRequestTimes[queue] = DateTime.UtcNow;

                return url;
            }
            finally
            {
                semaphore.Release();
            }
        }

        return null;
    }
}