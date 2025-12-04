using SearchRobot.Domain.Entities;

namespace SearchRobot.Application.RobotExtensions;

public static class UrlUtils
{
    public static string GetDomain(UrlObject urlObject)
    {
        return urlObject.Url;
    }
}