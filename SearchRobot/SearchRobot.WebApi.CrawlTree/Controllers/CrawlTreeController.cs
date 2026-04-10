using Microsoft.AspNetCore.Mvc;
using SearchRobot.Infrastructure.Persistence.Services;

namespace SearchRobot.WebApi.CrawlTree.Controllers;

[ApiController]
[Route("api/crawl-tree")]
public class CrawlTreeController(DomainTreeService domainTreeService) : ControllerBase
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
}
