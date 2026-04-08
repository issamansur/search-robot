using Microsoft.AspNetCore.Mvc;
using SearchRobot.WebApi.CrawlTree.RabbitMq;

namespace SearchRobot.WebApi.CrawlTree.Controllers;

[ApiController]
[Route("api/queues")]
public class RabbitMqController(RabbitMqManagementService managementService) : ControllerBase
{
    /// <summary>
    /// Список всех очередей RabbitMQ с количеством сообщений.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<QueueInfo>>> GetQueues(
        [FromQuery] QueueType type = QueueType.All,
        CancellationToken cancellationToken = default)
    {
        var queues = await managementService.GetQueuesAsync(cancellationToken);
        var filtered = QueueTypeFilter.Filter(queues, type).ToList();
        return Ok(filtered);
    }
}
