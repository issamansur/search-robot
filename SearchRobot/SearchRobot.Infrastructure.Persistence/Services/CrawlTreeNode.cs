namespace SearchRobot.Infrastructure.Persistence.Services;

public class CrawlTreeNode
{
    public string Url { get; init; } = string.Empty;
    public string? Title { get; init; }
    public DateTime CrawledAt { get; init; }
    public bool HasError { get; init; }
    public string? ErrorMessage { get; init; }
    public int Depth { get; init; }
    public List<CrawlTreeNode> Children { get; init; } = [];
}
