using System.Runtime.CompilerServices;

namespace SearchRobot.Core.UrlFrontier.Common.Extensions;

public static class QueueExtensions
{
    public static async IAsyncEnumerable<UrlObject> GetUrlsAsync(
        this IQueue queue,
        int millisecondsDelay = 1000,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var url = await queue.DequeueAsync(cancellationToken);

            if (url is not null)
                yield return url;
            else
                await Task.Delay(millisecondsDelay, cancellationToken);
        }
    }
}