using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SearchRobot.Infrastructure.Persistence;
using SearchRobot.Infrastructure.Storage;

namespace SearchRobot.WebApi.CrawlTree.Controllers;

[ApiController]
[Route("api/storage")]
public class StorageController(
    IDbContextFactory<CrawlerDbContext> dbFactory,
    IHtmlStorage htmlStorage) : ControllerBase
{
    /// <summary>
    /// Список страниц с сохранённым HTML в S3.
    /// </summary>
    [HttpGet("pages")]
    public async Task<IActionResult> GetPages(
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 30,
        CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        var query = db.CrawledPages
            .Where(p => p.HtmlStorageKey != null)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.SourceUrl.Contains(search) || (p.Title != null && p.Title.Contains(search)));

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(p => p.CrawledAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new
            {
                p.Id,
                p.SourceUrl,
                p.Title,
                p.Domain,
                p.CrawledAt,
                p.WordCount,
                p.HtmlStorageKey,
                p.HasError
            })
            .ToListAsync(cancellationToken);

        return Ok(new { total, page, pageSize, items });
    }

    /// <summary>
    /// Получить сырой HTML из S3 по ключу.
    /// </summary>
    [HttpGet("content")]
    public async Task<IActionResult> GetContent(
        [FromQuery] string key,
        CancellationToken cancellationToken = default)
    {
        var html = await htmlStorage.GetAsync(key, cancellationToken);

        if (html is null)
            return NotFound(new { message = $"Контент не найден: {key}" });

        return Content(html, "text/html; charset=utf-8");
    }
}
