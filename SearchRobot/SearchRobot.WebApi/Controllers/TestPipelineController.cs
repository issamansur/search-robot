using Microsoft.AspNetCore.Mvc;
using SearchRobot.Application.RobotExtensions.Common.Constants;
using SearchRobot.Application.RobotExtensions.SortQueues.RabbitMq;
using SearchRobot.Domain.Entities;

namespace SearchRobot.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TestPipelineController : ControllerBase
{
    private readonly IQueueFactory _queueFactory;

    public TestPipelineController(IQueueFactory queueFactory)
    {
        _queueFactory = queueFactory;
    }

    /// <summary>
    /// Добавить URL в начало конвейера (BeforePriorityQueue)
    /// </summary>
    [HttpPost("add-url")]
    public async Task<IActionResult> AddUrl([FromBody] string url, CancellationToken cancellationToken)
    {
        var urlObject = new UrlObject(url);
        var inputQueue = _queueFactory.CreateSimpleQueue(QueuesConstants.BeforePriorityQueueName);

        await inputQueue.EnqueueAsync(urlObject, cancellationToken);

        return Ok(new { message = "URL добавлен в конвейер", url });
    }

    /// <summary>
    /// Получить URL из конца конвейера (AfterPolitenessQueue)
    /// </summary>
    [HttpGet("get-url")]
    public async Task<IActionResult> GetUrl(CancellationToken cancellationToken)
    {
        var outputQueue = _queueFactory.CreateSimpleQueue(QueuesConstants.AfterPolitenessQueueName);
        var urlObject = await outputQueue.DequeueAsync(cancellationToken);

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

        var inputQueue = _queueFactory.CreateSimpleQueue(QueuesConstants.BeforePriorityQueueName);

        foreach (var url in urls)
        {
            var urlObject = new UrlObject(url);
            await inputQueue.EnqueueAsync(urlObject, cancellationToken);
        }

        return Ok(new
        {
            message = "Тестовые URL добавлены в конвейер",
            count = urls.Length,
            urls
        });
    }
}
