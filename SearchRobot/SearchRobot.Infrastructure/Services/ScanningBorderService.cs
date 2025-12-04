using System.Threading.Channels;
using SearchRobot.Application.Services;
using SearchRobot.Domain.Entities;

namespace SearchRobot.Infrastructure.Services;

public sealed class ScanningBorderService : IScanningBorderService
{
    private readonly Dictionary<string, Channel<UrlObject>> _queues = new();

    
}