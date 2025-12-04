using SearchRobot.Application.RobotExtensions.Common.Constants;
using SearchRobot.Application.RobotExtensions.SortQueues.RabbitMq;
using SearchRobot.Domain.Entities;

namespace SearchRobot.Application.RobotExtensions.Selectors;

public class PrioritySelector : BaseSelector
{
    // TODO: Custom weights for individual cases
    private List<int> CustomWeights { get; init; } = [];

    public PrioritySelector(IQueueFactory queueFactory)
    {
        OutputQueue = queueFactory.CreateSimpleQueue(QueuesConstants.BetweenPriorityAndPolitenessQueueName);
    }

    public override async Task<UrlObject?> TryDequeueOnceAsync(CancellationToken cancellationToken)
    {
        var qs = SnapshotQueues();
        var count = qs.Length;
        if (count == 0) return null;

        var weights = GetEffectiveWeights(count);

        for (int i = 0; i < count; i++)
        {
            var attempts = Math.Max(1, weights[i]);
            for (int a = 0; a < attempts; a++)
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(PerQueuePollTimeout);

                try
                {
                    var url = await qs[i].DequeueAsync(cts.Token);
                    if (url is not null) return url;
                }
                catch (OperationCanceledException)
                {
                    if (cancellationToken.IsCancellationRequested) throw;
                }
            }
        }

        return null;
    }

    private IReadOnlyList<int> GetEffectiveWeights(int n)
    {
        if (CustomWeights.Count == n && n > 0)
            return CustomWeights;

        var w = new int[n];
        for (var i = 0; i < n; i++)
            w[i] = 1 << Math.Max(0, (n - i - 1));
        return w;
    }
}