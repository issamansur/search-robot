using System.Text;
using System.Text.Json;

namespace SearchRobot.Core.ContentParser.WebApi.Services;

public class FrontierClient(HttpClient httpClient, ILogger<FrontierClient> logger)
{
    public async Task AddUrlsAsync(IEnumerable<string> urls, string parentUrl, CancellationToken cancellationToken)
    {
        var urlList = urls.ToList();
        if (urlList.Count == 0) return;

        var body = JsonSerializer.Serialize(new { Urls = urlList, ParentUrl = parentUrl });
        var content = new StringContent(body, Encoding.UTF8, "application/json");

        try
        {
            var response = await httpClient.PostAsync("/api/frontier/urls", content, cancellationToken);
            response.EnsureSuccessStatusCode();

            logger.LogDebug("Added {Count} URLs to frontier from {ParentUrl}", urlList.Count, parentUrl);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to add URLs to frontier from {ParentUrl}", parentUrl);
        }
    }
}
