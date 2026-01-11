using System.Net;

namespace SearchRobot.Application.Services.HtmlDownloader;

/// <summary>
/// Результат загрузки HTML страницы.
/// </summary>
public class DownloadResult
{
    public DownloadStatus Status { get; init; }
    public HttpStatusCode HttpStatusCode { get; init; }
    public string? Content { get; init; }
    public Dictionary<string, string> Headers { get; init; } = new();
    public string? RedirectUrl { get; init; }
    public string? ErrorMessage { get; init; }
    public TimeSpan Duration { get; init; }

    public bool IsSuccess => Status == DownloadStatus.Success;

    public static DownloadResult Success(string content, HttpStatusCode statusCode, Dictionary<string, string> headers, TimeSpan duration)
    {
        return new DownloadResult
        {
            Status = DownloadStatus.Success,
            HttpStatusCode = statusCode,
            Content = content,
            Headers = headers,
            Duration = duration
        };
    }

    public static DownloadResult Redirect(string redirectUrl, HttpStatusCode statusCode, TimeSpan duration)
    {
        return new DownloadResult
        {
            Status = DownloadStatus.Redirect,
            HttpStatusCode = statusCode,
            RedirectUrl = redirectUrl,
            Duration = duration
        };
    }

    public static DownloadResult Failed(string errorMessage, HttpStatusCode statusCode, TimeSpan duration)
    {
        return new DownloadResult
        {
            Status = DownloadStatus.Failed,
            HttpStatusCode = statusCode,
            ErrorMessage = errorMessage,
            Duration = duration
        };
    }

    public static DownloadResult Forbidden(string errorMessage, TimeSpan duration)
    {
        return new DownloadResult
        {
            Status = DownloadStatus.Forbidden,
            HttpStatusCode = HttpStatusCode.Forbidden,
            ErrorMessage = errorMessage,
            Duration = duration
        };
    }

    public static DownloadResult NotFound(TimeSpan duration)
    {
        return new DownloadResult
        {
            Status = DownloadStatus.NotFound,
            HttpStatusCode = HttpStatusCode.NotFound,
            Duration = duration
        };
    }

    public static DownloadResult RobotsTxtDisallowed(string url, TimeSpan duration)
    {
        return new DownloadResult
        {
            Status = DownloadStatus.RobotsTxtDisallowed,
            HttpStatusCode = HttpStatusCode.Forbidden,
            ErrorMessage = $"Robots.txt disallows crawling: {url}",
            Duration = duration
        };
    }
}

/// <summary>
/// Статус загрузки HTML страницы.
/// </summary>
public enum DownloadStatus
{
    Success,
    Failed,
    Forbidden,
    NotFound,
    Redirect,
    RobotsTxtDisallowed
}
