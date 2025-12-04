using SearchRobot.Application.RobotExtensions.Common.Constants;
using SearchRobot.Application.RobotExtensions.SortQueues.RabbitMq;
using SearchRobot.Domain.Entities;

namespace SearchRobot.Application.RobotExtensions.Selectors;

public class PolitenessSelector : BaseSelector
{
    private int _currentIndex;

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

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(PerQueuePollTimeout);

            try
            {
                var url = await queue.DequeueAsync(cts.Token);
                if (url is not null) return url;
            }
            catch (OperationCanceledException)
            {
                if (cancellationToken.IsCancellationRequested) throw;
            }
        }

        return null;
    }
}