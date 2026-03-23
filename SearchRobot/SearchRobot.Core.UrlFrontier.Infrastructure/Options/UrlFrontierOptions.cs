namespace SearchRobot.Core.UrlFrontier.Infrastructure.Options;

public class UrlFrontierOptions
{
    public const string SectionName = "UrlFrontier";

    public bool UseRabbitMq { get; set; } = false;
}
