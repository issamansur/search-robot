using Microsoft.Extensions.Logging;

namespace SearchRobot.Core.ContentSeen.Tests;

public class InMemoryUrlSeenServiceTests
{
    private readonly InMemoryUrlSeenService _sut;

    public InMemoryUrlSeenServiceTests()
    {
        var loggerMock = new Mock<ILogger<InMemoryUrlSeenService>>();
        _sut = new InMemoryUrlSeenService(loggerMock.Object);
    }

    [Fact]
    public async Task HasSeenAsync_WhenUrlNotSeen_ReturnsFalse()
    {
        // Arrange
        var url = "https://example.com/page";

        // Act
        var result = await _sut.HasSeenAsync(url);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task HasSeenAsync_WhenUrlSeen_ReturnsTrue()
    {
        // Arrange
        var url = "https://example.com/page";
        await _sut.MarkAsSeenAsync(url);

        // Act
        var result = await _sut.HasSeenAsync(url);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task MarkAsSeenAsync_AddsUrlToCache()
    {
        // Arrange
        var url = "https://example.com/page";

        // Act
        await _sut.MarkAsSeenAsync(url);

        // Assert
        var hasSeen = await _sut.HasSeenAsync(url);
        hasSeen.Should().BeTrue();
    }

    [Fact]
    public async Task MarkAsSeenAsync_CalledTwice_DoesNotThrow()
    {
        // Arrange
        var url = "https://example.com/page";

        // Act
        await _sut.MarkAsSeenAsync(url);
        await _sut.MarkAsSeenAsync(url);

        // Assert
        var hasSeen = await _sut.HasSeenAsync(url);
        hasSeen.Should().BeTrue();
    }

    [Theory]
    [InlineData("https://example.com/page", "https://example.com/page")]
    [InlineData("https://example.com/page", "https://EXAMPLE.COM/page")]
    [InlineData("https://example.com/page", "https://example.com/page/")]
    public async Task HasSeenAsync_WithNormalizedUrls_ReturnsTrue(string originalUrl, string checkUrl)
    {
        // Arrange
        await _sut.MarkAsSeenAsync(originalUrl);

        // Act
        var result = await _sut.HasSeenAsync(checkUrl);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task HasSeenContentAsync_WhenContentNotSeen_ReturnsFalse()
    {
        // Arrange
        var contentHash = "abc123hash";

        // Act
        var result = await _sut.HasSeenContentAsync(contentHash);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task HasSeenContentAsync_WhenContentSeen_ReturnsTrue()
    {
        // Arrange
        var contentHash = "abc123hash";
        var url = "https://example.com/page";
        await _sut.MarkContentAsSeenAsync(url, contentHash);

        // Act
        var result = await _sut.HasSeenContentAsync(contentHash);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task MarkContentAsSeenAsync_StoresFirstUrl()
    {
        // Arrange
        var contentHash = "abc123hash";
        var firstUrl = "https://example.com/page1";
        var secondUrl = "https://example.com/page2";

        // Act
        await _sut.MarkContentAsSeenAsync(firstUrl, contentHash);
        await _sut.MarkContentAsSeenAsync(secondUrl, contentHash);

        // Assert
        var storedUrl = await _sut.GetFirstUrlByContentHashAsync(contentHash);
        storedUrl.Should().Be(firstUrl);
    }

    [Fact]
    public async Task GetFirstUrlByContentHashAsync_WhenNotFound_ReturnsNull()
    {
        // Arrange
        var contentHash = "abc123hash";

        // Act
        var result = await _sut.GetFirstUrlByContentHashAsync(contentHash);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task HasSeenContentAsync_WithEmptyHash_ReturnsFalse()
    {
        // Act
        var result = await _sut.HasSeenContentAsync("");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task GetFirstUrlByContentHashAsync_WithEmptyHash_ReturnsNull()
    {
        // Act
        var result = await _sut.GetFirstUrlByContentHashAsync("");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task ClearCache_RemovesAllUrlsAndContentHashes()
    {
        // Arrange
        await _sut.MarkAsSeenAsync("https://example.com/page1");
        await _sut.MarkAsSeenAsync("https://example.com/page2");
        await _sut.MarkContentAsSeenAsync("https://example.com/page1", "hash1");

        // Act
        _sut.ClearCache();

        // Assert
        _sut.GetSeenUrlsCount().Should().Be(0);
        _sut.GetContentHashesCount().Should().Be(0);
    }

    [Fact]
    public async Task GetSeenUrlsCount_ReturnsCorrectCount()
    {
        // Arrange
        await _sut.MarkAsSeenAsync("https://example.com/page1");
        await _sut.MarkAsSeenAsync("https://example.com/page2");
        await _sut.MarkAsSeenAsync("https://example.com/page3");

        // Act
        var count = _sut.GetSeenUrlsCount();

        // Assert
        count.Should().Be(3);
    }

    [Fact]
    public async Task GetContentHashesCount_ReturnsCorrectCount()
    {
        // Arrange
        await _sut.MarkContentAsSeenAsync("https://example.com/page1", "hash1");
        await _sut.MarkContentAsSeenAsync("https://example.com/page2", "hash2");

        // Act
        var count = _sut.GetContentHashesCount();

        // Assert
        count.Should().Be(2);
    }
}
