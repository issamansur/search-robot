using System.Security.Cryptography;
using System.Text;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SearchRobot.Infrastructure.Storage.Options;

namespace SearchRobot.Infrastructure.Storage;

public class S3HtmlStorage(
    IAmazonS3 s3Client,
    IOptions<S3Options> options,
    ILogger<S3HtmlStorage> logger) : IHtmlStorage
{
    private string BucketName => options.Value.BucketName;

    public async Task<string> SaveAsync(string url, string html, CancellationToken cancellationToken = default)
    {
        var key = BuildKey(url);

        var request = new PutObjectRequest
        {
            BucketName = BucketName,
            Key = key,
            ContentBody = html,
            ContentType = "text/html; charset=utf-8"
        };

        try
        {
            await s3Client.PutObjectAsync(request, cancellationToken);
            logger.LogDebug("Saved HTML to S3: {Key}", key);
            return key;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to save HTML to S3 for URL: {Url}", url);
            throw;
        }
    }

    public async Task<string?> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new GetObjectRequest
            {
                BucketName = BucketName,
                Key = key
            };

            var response = await s3Client.GetObjectAsync(request, cancellationToken);
            using var reader = new StreamReader(response.ResponseStream);
            return await reader.ReadToEndAsync(cancellationToken);
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            logger.LogWarning("HTML not found in S3: {Key}", key);
            return null;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to get HTML from S3: {Key}", key);
            throw;
        }
    }

    /// <summary>
    /// Формирует ключ объекта: {domain}/{sha256_url}.html
    /// </summary>
    private static string BuildKey(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            var hash = ComputeHash(url);
            return $"unknown/{hash}.html";
        }

        var domain = uri.Host.ToLowerInvariant();
        var urlHash = ComputeHash(url);
        return $"{domain}/{urlHash}.html";
    }

    private static string ComputeHash(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
