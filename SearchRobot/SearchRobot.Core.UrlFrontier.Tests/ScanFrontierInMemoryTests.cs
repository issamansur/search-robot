using Microsoft.Extensions.Logging;
using SearchRobot.Core.Common.Entities;
using SearchRobot.Core.UrlFrontier.Infrastructure;
using SearchRobot.Core.UrlFrontier.Infrastructure.Blocks;
using SearchRobot.Core.UrlFrontier.Infrastructure.Queues.InMemory;
using SearchRobot.Core.UrlFrontier.Infrastructure.Routers;
using SearchRobot.Core.UrlFrontier.Infrastructure.Selectors;

namespace SearchRobot.Core.UrlFrontier.Tests;

public class ScanFrontierInMemoryTests : IAsyncLifetime
{
    private readonly ScanFrontier _sut;
    private readonly CancellationTokenSource _cts;

    // Delay between requests because of politeness (when we have 1 domain)
    private readonly int _delayBetweenRequests;

    private int DefaultDelayOfRequest => 500;

    public ScanFrontierInMemoryTests()
    {
        _cts = new CancellationTokenSource();

        // Setup real dependencies with InMemory queues
        var queueFactory = new InMemoryQueueFactory<UrlObject>();

        var priorityRouterLogger = new Mock<ILogger<PriorityRouter>>();
        var priorityRouter = new PriorityRouter(priorityRouterLogger.Object);

        var politenessRouterLogger = new Mock<ILogger<PolitenessRouter>>();
        var politenessRouter = new PolitenessRouter(politenessRouterLogger.Object);

        var prioritySelector = new PrioritySelector();
        var politenessSelector = new PolitenessSelector();

        var priorityBlockLogger = new Mock<ILogger<PriorityBlock>>();
        var priorityBlock = new PriorityBlock(
            priorityRouter,
            prioritySelector,
            queueFactory,
            priorityBlockLogger.Object
        );

        var politenessBlockLogger = new Mock<ILogger<PolitenessBlock>>();
        var politenessBlock = new PolitenessBlock(
            politenessRouter,
            politenessSelector,
            queueFactory,
            politenessBlockLogger.Object
        );

        var scanFrontierLogger = new Mock<ILogger<ScanFrontier>>();
        _sut = new ScanFrontier(
            queueFactory,
            priorityBlock,
            politenessBlock,
            scanFrontierLogger.Object
        );

        // Set settings
        _delayBetweenRequests = (int)politenessSelector.DelayBetweenRequests.TotalMilliseconds;
    }

    public async Task InitializeAsync()
    {
        // Start the pipeline
        _ = _sut.StartAsync(_cts.Token);
        // Give the pipeline time to start
        await Task.Delay(DefaultDelayOfRequest);
    }

    public async Task DisposeAsync()
    {
        await _cts.CancelAsync();
        await _sut.StopAsync(CancellationToken.None);
        _cts.Dispose();
    }

    [Fact]
    public async Task AddUrlAsync_AndTryGetUrlAsync_ShouldReturnSameUrl()
    {
        // Arrange
        var url = "https://example.com/page1";

        // Act
        await _sut.AddUrlAsync(url, CancellationToken.None);
        await Task.Delay(DefaultDelayOfRequest);

        var result = await _sut.TryGetUrlAsync(CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.Url.Should().Be(url);
    }

    [Fact]
    public async Task AddUrlsAsync_ShouldAddMultipleUrls_AndAllCanBeRetrieved()
    {
        // Arrange
        var urls = new[]
        {
            "https://example.com/page1",
            "https://example.com/page2",
            "https://example.com/page3"
        };

        // Act
        await _sut.AddUrlsAsync(urls, null, CancellationToken.None);
        await Task.Delay(urls.Length * _delayBetweenRequests + DefaultDelayOfRequest);

        var results = new List<UrlObject>();
        for (int i = 0; i < urls.Length; i++)
        {
            var result = await _sut.TryGetUrlAsync(CancellationToken.None);
            if (result != null)
            {
                results.Add(result);
            }
        }

        // Assert
        results.Should().HaveCount(urls.Length);
        results.Select(r => r.Url).Should().BeEquivalentTo(urls);
    }

    [Fact]
    public async Task TryGetUrlAsync_WhenNoUrlsAdded_ShouldReturnNull()
    {
        // Act
        var result = await _sut.TryGetUrlAsync(CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetUrlAsync_WhenUrlExists_ShouldReturnUrl()
    {
        // Arrange
        var url = "https://example.com/test";
        await _sut.AddUrlAsync(url, CancellationToken.None);
        await Task.Delay(DefaultDelayOfRequest);

        // Act
        var result = await _sut.GetUrlAsync(CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Url.Should().Be(url);
    }

    [Fact]
    public async Task GetUrlAsync_WhenNoUrlsAdded_ShouldThrowInvalidOperationException()
    {
        // Act
        var act = async () => await _sut.GetUrlAsync(CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Очередь пуста");
    }

    [Fact]
    public async Task PipelineProcessing_WithSameDomain_ShouldRespectPoliteness()
    {
        // Arrange
        var urls = new[]
        {
            "https://example.com/page1",
            "https://example.com/page2",
            "https://example.com/page3"
        };

        // Act
        await _sut.AddUrlsAsync(urls, null, CancellationToken.None);
        await Task.Delay(DefaultDelayOfRequest);

        var result1 = await _sut.TryGetUrlAsync(CancellationToken.None);
        var result2 = await _sut.TryGetUrlAsync(CancellationToken.None);

        // Assert
        result1.Should().NotBeNull();
        result2.Should().BeNull();
    }

    [Fact]
    public async Task PipelineProcessing_WithDifferentDomains_ShouldProcessInParallel()
    {
        // Arrange
        var urls = new[]
        {
            "https://example.com/page1",
            "https://google.com/page1",
            "https://github.com/page1"
        };

        // Act
        await _sut.AddUrlsAsync(urls, null, CancellationToken.None);
        await Task.Delay(DefaultDelayOfRequest);

        var results = new List<UrlObject>();
        for (int i = 0; i < urls.Length; i++)
        {
            var result = await _sut.TryGetUrlAsync(CancellationToken.None);
            if (result != null)
            {
                results.Add(result);
            }
        }

        // Assert
        // Different domains should be available without politeness delays between them
        results.Should().HaveCount(urls.Length);
        results.Select(r => r.Url).Should().BeEquivalentTo(urls);
    }

    [Fact]
    public async Task GetUrlsAsync_ShouldReturnStreamOfUrls()
    {
        // Arrange
        var urls = new[]
        {
            "https://example.com/page1",
            "https://google.com/page2",
            "https://github.com/page3"
        };
        await _sut.AddUrlsAsync(urls, null, CancellationToken.None);
        await Task.Delay(DefaultDelayOfRequest);

        // Act
        var results = new List<UrlObject>();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));

        await foreach (var urlObject in _sut.GetUrlsAsync(cts.Token))
        {
            results.Add(urlObject);
            if (results.Count >= urls.Length)
            {
                break;
            }
        }

        // Assert
        results.Should().HaveCount(urls.Length);
        results.Select(r => r.Url).Should().BeEquivalentTo(urls);
    }

    [Fact]
    public async Task AddUrlsAsync_WithEmptyCollection_ShouldNotAddAnything()
    {
        // Arrange
        var urls = Array.Empty<string>();

        // Act
        await _sut.AddUrlsAsync(urls, null, CancellationToken.None);
        await Task.Delay(DefaultDelayOfRequest);

        var result = await _sut.TryGetUrlAsync(CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task PipelineProcessing_WithInvalidUrl_ShouldStillProcess()
    {
        // Arrange
        var validUrl = "https://example.com/page1";
        var invalidUrl = "not-a-valid-url";

        // Act
        await _sut.AddUrlAsync(validUrl, CancellationToken.None);
        await _sut.AddUrlAsync(invalidUrl, CancellationToken.None);
        await Task.Delay(DefaultDelayOfRequest);

        var result1 = await _sut.TryGetUrlAsync(CancellationToken.None);
        var result2 = await _sut.TryGetUrlAsync(CancellationToken.None);

        // Assert
        result1.Should().NotBeNull();
        result2.Should().NotBeNull();
        // Both URLs should be processed (invalid URL routed to "unknown" domain)
    }
}
