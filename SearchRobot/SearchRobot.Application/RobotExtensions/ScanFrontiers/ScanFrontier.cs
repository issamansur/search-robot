using System.Collections.Concurrent;
using System.Threading.Channels;
using SearchRobot.Application.RobotExtensions.SortQueues.InMemory;
using SearchRobot.Domain.Entities;

namespace SearchRobot.Application.RobotExtensions.ScanFrontiers;

public class ScanFrontier
{
    private readonly Channel<UrlObject> _inputQueue;
    private readonly ConcurrentDictionary<int, PriorityQueue> _priority = new();
    private readonly ConcurrentDictionary<string, PolitenessQueue> _politeness = new();

    public ScanFrontier()
    {
        _inputQueue = Channel.CreateUnbounded<UrlObject>();
    }

    /// <summary>
    /// Adding URL-object to queue for scanning.
    /// </summary>
    /// <param name="urlObject">URL-object.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task AddUrl(UrlObject urlObject, CancellationToken cancellationToken)
    {
        await _inputQueue.Writer.WriteAsync(urlObject, cancellationToken);
    }

    public async Task ProcessUrls(CancellationToken cancellationToken = default)
    {
        await foreach (var url in _inputQueue.Reader.ReadAllAsync(cancellationToken))
        {
            await ProcessUrl(url, cancellationToken);
        }
    }

    public async Task ProcessUrl(UrlObject urlObject, CancellationToken cancellationToken)
    {
        var domain = new Uri(urlObject.Url).Host;

        var channel = _politeness.GetOrAdd(domain, _ => new PolitenessQueue(domain));
    }
}