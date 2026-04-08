using Microsoft.AspNetCore.Mvc;
using SearchRobot.Core.Common.Entities;
using SearchRobot.Core.UrlFrontier.Infrastructure;

namespace SearchRobot.Core.UrlFrontier.WebApi.Controllers;

[ApiController]
[Route("api/frontier")]
public class UrlFrontierController(ScanFrontier frontier) : ControllerBase
{
    /// <summary>
    /// Добавить один URL в границу сканирования.
    /// </summary>
    [HttpPost("url")]
    public async Task<IActionResult> AddUrl(
        [FromBody] AddUrlRequest request,
        CancellationToken cancellationToken)
    {
        await frontier.Initialized;
        await frontier.AddUrlAsync(request.Url, cancellationToken);
        return Accepted();
    }

    /// <summary>
    /// Добавить несколько URL в границу сканирования.
    /// </summary>
    [HttpPost("urls")]
    public async Task<IActionResult> AddUrls(
        [FromBody] AddUrlsRequest request,
        CancellationToken cancellationToken)
    {
        await frontier.Initialized;
        await frontier.AddUrlsAsync(request.Urls, request.ParentUrl, cancellationToken);
        return Accepted(new { added = request.Urls.Count });
    }

    /// <summary>
    /// Получить следующий URL из границы сканирования.
    /// Ждёт появления URL если очередь пуста.
    /// </summary>
    [HttpGet("url")]
    public async Task<ActionResult<UrlObject>> GetUrl(CancellationToken cancellationToken)
    {
        await frontier.Initialized;
        var url = await frontier.GetUrlAsync(cancellationToken);
        return Ok(url);
    }

    /// <summary>
    /// Попытаться получить URL без ожидания.
    /// Возвращает 204 No Content если очередь пуста.
    /// </summary>
    [HttpGet("url/try")]
    public async Task<ActionResult<UrlObject>> TryGetUrl(CancellationToken cancellationToken)
    {
        await frontier.Initialized;
        var url = await frontier.TryGetUrlAsync(cancellationToken);
        return url is null ? NoContent() : Ok(url);
    }
}

public record AddUrlRequest(string Url);

public record AddUrlsRequest(List<string> Urls, string? ParentUrl = null);
