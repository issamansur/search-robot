using Microsoft.AspNetCore.Mvc;
using SearchRobot.Application.RobotExtensions.ScanFrontiers;

namespace SearchRobot.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TestPipelineController(ScanFrontier scanFrontier) : ControllerBase
{
    /// <summary>
    /// Добавить URL в начало конвейера
    /// </summary>
    [HttpPost("add-url")]
    public async Task<IActionResult> AddUrl([FromBody] string url, CancellationToken cancellationToken)
    {
        await scanFrontier.AddUrlAsync(url, cancellationToken);
        return Ok(new { message = "URL добавлен в конвейер", url });
    }

    /// <summary>
    /// Получить URL из конца конвейера
    /// </summary>
    [HttpGet("get-url")]
    public async Task<IActionResult> GetUrl(CancellationToken cancellationToken)
    {
        var urlObject = await scanFrontier.TryGetUrlAsync(cancellationToken);

        if (urlObject is null)
        {
            return NotFound(new { message = "Очередь пуста" });
        }

        return Ok(new { url = urlObject.Url });
    }

    /// <summary>
    /// Проверить работу конвейера - добавить несколько URL
    /// </summary>
    [HttpPost("test")]
    public async Task<IActionResult> TestPipeline(CancellationToken cancellationToken)
    {
        var urls = new[]
        {
            "https://example.com/page1",
            "https://example.com/page2",
            "https://google.com/search",
            "https://github.com/user/repo",
            "https://google.com/maps",
        };

        await scanFrontier.AddUrlsAsync(urls, cancellationToken);

        return Ok(new
        {
            message = "Тестовые URL добавлены в конвейер",
            count = urls.Length,
            urls
        });
    }
}
