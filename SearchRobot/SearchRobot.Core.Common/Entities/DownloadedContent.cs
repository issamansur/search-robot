namespace SearchRobot.Core.Common.Entities;

public record DownloadedContent(
    string Url,
    string? ParentUrl,
    string HtmlContent
);
