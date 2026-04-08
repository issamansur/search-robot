using Microsoft.AspNetCore.Mvc;
using SearchRobot.Infrastructure.Persistence.Services;

namespace SearchRobot.WebApi.CrawlTree.Controllers;

[ApiController]
[Route("api/crawl-tree")]
public class CrawlTreeController(
    CrawlTreeService crawlTreeService,
    DomainTreeService domainTreeService) : ControllerBase
{
    /// <summary>
    /// Возвращает список всех доменов из БД с их путями, количеством страниц и внешними доменами.
    /// </summary>
    [HttpGet("domains")]
    public async Task<IActionResult> GetDomains(
        [FromQuery] int maxDepth = 5,
        [FromQuery] int? topN = null,
        CancellationToken cancellationToken = default)
    {
        var domains = await domainTreeService.GetSeedDomainTreesAsync(maxDepth, topN, cancellationToken);
        return Ok(domains);
    }

    /// <summary>
    /// Возвращает дерево обхода начиная с указанного URL (по страницам).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetTree(
        [FromQuery] string rootUrl,
        [FromQuery] int maxDepth = 10,
        CancellationToken cancellationToken = default)
    {
        var tree = await crawlTreeService.GetTreeAsync(rootUrl, maxDepth, cancellationToken);

        if (tree is null)
            return NotFound(new { message = $"URL не найден в БД: {rootUrl}" });

        return Ok(tree);
    }

    /// <summary>
    /// Возвращает список seed-URL — страниц, которые не являются дочерними ни для одной другой.
    /// </summary>
    [HttpGet("roots")]
    public async Task<IActionResult> GetRoots(CancellationToken cancellationToken = default)
    {
        var roots = await crawlTreeService.GetRootsAsync(cancellationToken);
        return Ok(roots);
    }
}
