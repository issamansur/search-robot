using SearchRobot.Core.Common.Entities;

namespace SearchRobot.Core.Common.Utils;

public static class UrlUtils
{
    /// <summary>
    /// Возвращает корневой домен для политики вежливости (rate limiting).
    /// ads.google.com → google.com, www.example.co.uk → example.co.uk
    /// </summary>
    public static string GetDomain(UrlObject urlObject)
    {
        try
        {
            var host = new Uri(urlObject.Url).Host;
            return GetRootDomain(host);
        }
        catch (UriFormatException)
        {
            return urlObject.Url;
        }
    }

    private static string GetRootDomain(string host)
    {
        var parts = host.Split('.');
        return parts.Length > 2 ? string.Join(".", parts[^2..]) : host;
    }
}