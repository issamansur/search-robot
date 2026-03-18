using Microsoft.Extensions.DependencyInjection;

namespace SearchRobot.Core.ContentSeen;

public static class DependencyInjection
{
    public static void AddContentSeenService(this IServiceCollection services)
    {
        services.AddSingleton<IUrlSeenService, InMemoryUrlSeenService>();
    }
}