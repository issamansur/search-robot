using SearchRobot.Core.Common.Entities;
using SearchRobot.Core.UrlFrontier.Infrastructure;
using SearchRobot.Core.UrlFrontier.Tests.Fixtures;

namespace SearchRobot.Core.UrlFrontier.Tests;

[CollectionDefinition("NonParallel", DisableParallelization = true)]
public class ScanFrontierRabbitMqTests : IClassFixture<RabbitMqFixture>
{
    private readonly RabbitMqFixture _fixture;
    private readonly ScanFrontier _sut;
    private readonly int _delayBetweenRequests;
    private readonly int DefaultDelayOfRequest = 500;

    public ScanFrontierRabbitMqTests(RabbitMqFixture fixture)
    {
        _fixture = fixture;
        _sut = _fixture.ScanFrontier;
        _delayBetweenRequests = (int)_fixture.PolitenessSelector.DelayBetweenRequests.TotalMilliseconds;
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

        await Task.Delay(_delayBetweenRequests);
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
        await _sut.AddUrlsAsync(urls, CancellationToken.None);
        await Task.Delay(urls.Length * _delayBetweenRequests + DefaultDelayOfRequest);

        var results = new List<UrlObject>();
        for (var i = 0; i < urls.Length; i++)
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

        await Task.Delay(_delayBetweenRequests);
    }

    [Fact]
    public async Task TryGetUrlAsync_WhenNoUrlsAdded_ShouldReturnNull()
    {
        // Act
        var result = await _sut.TryGetUrlAsync(CancellationToken.None);

        // Assert
        result.Should().BeNull();

        await Task.Delay(_delayBetweenRequests);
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

        await Task.Delay(_delayBetweenRequests);
    }

    [Fact]
    public async Task GetUrlAsync_WhenNoUrlsAdded_ShouldThrowInvalidOperationException()
    {
        // Act
        var act = async () => await _sut.GetUrlAsync(CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Очередь пуста");

        await Task.Delay(_delayBetweenRequests);
    }

    [Fact]
    public async Task PipelineProcessing_WithSameDomain_ShouldRespectPoliteness()
    {
        // Arrange
        var urls = new[]
        {
            "https://example.com/critical1",
            "https://example.com/critical2",
            "https://example.com/critical3"
        };

        // Act
        await _sut.AddUrlsAsync(urls, CancellationToken.None);
        await Task.Delay(DefaultDelayOfRequest);

        var result1 = await _sut.TryGetUrlAsync(CancellationToken.None);
        var result2 = await _sut.TryGetUrlAsync(CancellationToken.None);
        var result3 = await _sut.TryGetUrlAsync(CancellationToken.None);

        // Assert
        result1.Should().NotBeNull();
        result2.Should().BeNull();
        result3.Should().BeNull();

        // We need to receive other messages (for consistency between start and end)
        await Task.Delay(_delayBetweenRequests * 2);
        await _sut.TryGetUrlAsync(CancellationToken.None);
        await _sut.TryGetUrlAsync(CancellationToken.None);

        await Task.Delay(_delayBetweenRequests);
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
        await _sut.AddUrlsAsync(urls, CancellationToken.None);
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

        await Task.Delay(_delayBetweenRequests);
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
        await _sut.AddUrlsAsync(urls, CancellationToken.None);
        await Task.Delay(DefaultDelayOfRequest);

        // Act
        var results = new List<UrlObject>();
        //using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));

        await foreach (var urlObject in _sut.GetUrlsAsync(CancellationToken.None))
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

        await Task.Delay(_delayBetweenRequests);
    }

    [Fact]
    public async Task AddUrlsAsync_WithEmptyCollection_ShouldNotAddAnything()
    {
        // Arrange
        var urls = Array.Empty<string>();

        // Act
        await _sut.AddUrlsAsync(urls, CancellationToken.None);
        await Task.Delay(DefaultDelayOfRequest);

        var result = await _sut.TryGetUrlAsync(CancellationToken.None);

        // Assert
        result.Should().BeNull();

        await Task.Delay(_delayBetweenRequests);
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

        await Task.Delay(_delayBetweenRequests);
    }
}
