using Microsoft.Extensions.Logging;

namespace SearchRobot.Core.HtmlDownloader.Tests;

public class RobotsTxtRulesTests
{
    [Fact]
    public void Parse_EmptyContent_AllowsAllPaths()
    {
        // Arrange
        var content = "";
        var userAgent = "TestBot";

        // Act
        var rules = RobotsTxtRules.Parse(content, userAgent);

        // Assert
        rules.IsAllowed("/any/path").Should().BeTrue();
        rules.IsAllowed("/").Should().BeTrue();
    }

    [Fact]
    public void Parse_DisallowAll_BlocksAllPaths()
    {
        // Arrange
        var content = @"
User-agent: *
Disallow: /
";
        var userAgent = "TestBot";

        // Act
        var rules = RobotsTxtRules.Parse(content, userAgent);

        // Assert
        rules.IsAllowed("/").Should().BeFalse();
        rules.IsAllowed("/page").Should().BeFalse();
        rules.IsAllowed("/admin").Should().BeFalse();
    }

    [Fact]
    public void Parse_DisallowSpecificPath_BlocksOnlyThatPath()
    {
        // Arrange
        var content = @"
User-agent: *
Disallow: /admin
";
        var userAgent = "TestBot";

        // Act
        var rules = RobotsTxtRules.Parse(content, userAgent);

        // Assert
        rules.IsAllowed("/admin").Should().BeFalse();
        rules.IsAllowed("/admin/panel").Should().BeFalse();
        rules.IsAllowed("/page").Should().BeTrue();
        rules.IsAllowed("/").Should().BeTrue();
    }

    [Fact]
    public void Parse_AllowOverridesDisallow()
    {
        // Arrange
        var content = @"
User-agent: *
Disallow: /admin
Allow: /admin/public
";
        var userAgent = "TestBot";

        // Act
        var rules = RobotsTxtRules.Parse(content, userAgent);

        // Assert
        rules.IsAllowed("/admin/public").Should().BeTrue();
        rules.IsAllowed("/admin/public/page").Should().BeTrue();
        rules.IsAllowed("/admin/private").Should().BeFalse();
    }

    [Fact]
    public void Parse_SpecificUserAgent_AppliesCorrectRules()
    {
        // Arrange
        var content = @"
User-agent: TestBot
Disallow: /test

User-agent: *
Disallow: /admin
";
        var userAgent = "TestBot";

        // Act
        var rules = RobotsTxtRules.Parse(content, userAgent);

        // Assert
        rules.IsAllowed("/test").Should().BeFalse();
        rules.IsAllowed("/admin").Should().BeTrue(); // Не применяется для TestBot
    }

    [Fact]
    public void Parse_WildcardPattern_MatchesPrefix()
    {
        // Arrange
        var content = @"
User-agent: *
Disallow: /private*
";
        var userAgent = "TestBot";

        // Act
        var rules = RobotsTxtRules.Parse(content, userAgent);

        // Assert
        rules.IsAllowed("/private").Should().BeFalse();
        rules.IsAllowed("/private/page").Should().BeFalse();
        rules.IsAllowed("/private-data").Should().BeFalse();
        rules.IsAllowed("/public").Should().BeTrue();
    }

    [Fact]
    public void Parse_CommentsAndEmptyLines_AreIgnored()
    {
        // Arrange
        var content = @"
# This is a comment
User-agent: *

# Another comment
Disallow: /admin

";
        var userAgent = "TestBot";

        // Act
        var rules = RobotsTxtRules.Parse(content, userAgent);

        // Assert
        rules.IsAllowed("/admin").Should().BeFalse();
        rules.IsAllowed("/page").Should().BeTrue();
    }

    [Fact]
    public void Parse_CaseInsensitive_DirectivesWork()
    {
        // Arrange
        var content = @"
user-agent: *
DISALLOW: /Admin
";
        var userAgent = "TestBot";

        // Act
        var rules = RobotsTxtRules.Parse(content, userAgent);

        // Assert
        rules.IsAllowed("/admin").Should().BeFalse();
        rules.IsAllowed("/Admin").Should().BeFalse();
        rules.IsAllowed("/ADMIN").Should().BeFalse();
    }
}
