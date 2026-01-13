using Microsoft.Extensions.DependencyInjection;

namespace SearchRobot.Core.ContentParser;

public static class DependencyInjection
{
    public static void AddContentParser(this IServiceCollection services)
    {
        services.AddSingleton<IContentAnalyzer, HtmlContentAnalyzer>();
    }
}