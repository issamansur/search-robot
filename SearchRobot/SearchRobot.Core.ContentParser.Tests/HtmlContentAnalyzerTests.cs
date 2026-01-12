using Microsoft.Extensions.Logging;

namespace SearchRobot.Core.ContentParser.Tests;

public class HtmlContentAnalyzerTests
{
    private readonly HtmlContentAnalyzer _sut;
    private readonly Mock<ILogger<HtmlContentAnalyzer>> _loggerMock;

    public HtmlContentAnalyzerTests()
    {
        _loggerMock = new Mock<ILogger<HtmlContentAnalyzer>>();
        _sut = new HtmlContentAnalyzer(_loggerMock.Object);
    }

    [Fact]
    public async Task AnalyzeAsync_WithSimpleHtml_ExtractsBasicInfo()
    {
        // Arrange
        var html = @"
<!DOCTYPE html>
<html>
<head>
    <title>Test Page</title>
</head>
<body>
    <p>Hello World</p>
</body>
</html>";
        var url = "https://example.com/page";

        // Act
        var result = await _sut.AnalyzeAsync(html, url);

        // Assert
        result.HasError.Should().BeFalse();
        result.Metadata.Title.Should().Be("Test Page");
        result.WordCount.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task AnalyzeAsync_WithLinks_ExtractsThem()
    {
        // Arrange
        var html = @"
<!DOCTYPE html>
<html>
<head>
    <title>Test Page</title>
</head>
<body>
    <a href=""https://example.com/page1"">Link 1</a>
    <a href=""https://example.com/page2"">Link 2</a>
    <a href=""https://external.com/page"">External Link</a>
</body>
</html>";
        var url = "https://example.com/page";

        // Act
        var result = await _sut.AnalyzeAsync(html, url);

        // Assert
        result.Links.Should().HaveCountGreaterOrEqualTo(3);
        result.InternalLinks.Should().HaveCountGreaterOrEqualTo(2);
        result.ExternalLinks.Should().HaveCountGreaterOrEqualTo(1);
    }

    [Fact]
    public async Task AnalyzeAsync_WithMetaTags_ExtractsThem()
    {
        // Arrange
        var html = @"
<!DOCTYPE html>
<html>
<head>
    <title>Test Page</title>
    <meta name=""description"" content=""This is a test page"">
    <meta name=""keywords"" content=""test, page"">
</head>
<body>
    <p>Content</p>
</body>
</html>";
        var url = "https://example.com/page";

        // Act
        var result = await _sut.AnalyzeAsync(html, url);

        // Assert
        result.Metadata.Description.Should().Be("This is a test page");
        result.Metadata.Keywords.Should().Be("test, page");
    }

    [Fact]
    public async Task AnalyzeAsync_GeneratesContentHash()
    {
        // Arrange
        var html = @"
<!DOCTYPE html>
<html>
<head>
    <title>Test Page</title>
</head>
<body>
    <p>Hello World</p>
</body>
</html>";
        var url = "https://example.com/page";

        // Act
        var result = await _sut.AnalyzeAsync(html, url);

        // Assert
        result.ContentHash.Should().NotBeNullOrEmpty();
        result.ContentHash.Length.Should().BeGreaterThan(10);
    }

    [Fact]
    public async Task AnalyzeAsync_SameContent_GeneratesSameHash()
    {
        // Arrange
        var html = @"<html><body><p>Test</p></body></html>";
        var url1 = "https://example.com/page1";
        var url2 = "https://example.com/page2";

        // Act
        var result1 = await _sut.AnalyzeAsync(html, url1);
        var result2 = await _sut.AnalyzeAsync(html, url2);

        // Assert
        result1.ContentHash.Should().Be(result2.ContentHash);
    }

    [Fact]
    public async Task AnalyzeAsync_WithEmptyHtml_ReturnsError()
    {
        // Arrange
        var html = "";
        var url = "https://example.com/page";

        // Act
        var result = await _sut.AnalyzeAsync(html, url);

        // Assert
        result.HasError.Should().BeTrue();
        result.ErrorMessage.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task AnalyzeAsync_WithNullHtml_ReturnsError()
    {
        // Arrange
        string? html = null;
        var url = "https://example.com/page";

        // Act
        var result = await _sut.AnalyzeAsync(html!, url);

        // Assert
        result.HasError.Should().BeTrue();
    }

    [Fact]
    public async Task AnalyzeAsync_WithRelativeLinks_ResolvesThemToAbsolute()
    {
        // Arrange
        var html = @"
<!DOCTYPE html>
<html>
<head>
    <title>Test Page</title>
</head>
<body>
    <a href=""/page1"">Link 1</a>
    <a href=""page2"">Link 2</a>
    <a href=""../page3"">Link 3</a>
</body>
</html>";
        var url = "https://example.com/test/page";

        // Act
        var result = await _sut.AnalyzeAsync(html, url);

        // Assert
        result.Links.Should().AllSatisfy(link =>
            link.Should().StartWith("http"));
    }
}
