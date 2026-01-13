using SearchRobot.Core.Common.Entities;

namespace SearchRobot.Core.Common.Utils;

public static class UrlUtils
{
    public static string GetDomain(UrlObject urlObject)
    {
        try
        {
            var uri = new Uri(urlObject.Url);
            return uri.Host; // Возвращаем хост (например: "example.com")
        }
        catch (UriFormatException)
        {
            // Если URL невалидный, возвращаем оригинальную строку
            // В продакшене лучше логировать это
            return urlObject.Url;
        }
    }
}