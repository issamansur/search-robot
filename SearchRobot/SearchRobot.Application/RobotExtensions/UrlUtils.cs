using SearchRobot.Domain.Entities;

namespace SearchRobot.Application.RobotExtensions;

public static class UrlUtils
{
    // FIX #2: Извлекаем домен из URL, а не возвращаем весь URL
    // Проблема: PolitenessRouter использует домен как ключ для очереди вежливости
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