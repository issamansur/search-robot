using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace SearchRobot.Infrastructure.Cleaner.Cleaners;

public class S3Cleaner(IConfiguration configuration, ILogger<S3Cleaner> logger)
{
    public async Task CleanAsync(CancellationToken cancellationToken = default)
    {
        var bucket = configuration["S3:BucketName"] ?? "crawler-html";
        using var client = CreateClient();

        var deleted = 0;
        string? continuationToken = null;

        do
        {
            var listResponse = await client.ListObjectsV2Async(new ListObjectsV2Request
            {
                BucketName = bucket,
                ContinuationToken = continuationToken
            }, cancellationToken);

            if (listResponse.S3Objects.Count > 0)
            {
                var deleteRequest = new DeleteObjectsRequest
                {
                    BucketName = bucket,
                    Objects = listResponse.S3Objects
                        .Select(o => new KeyVersion { Key = o.Key })
                        .ToList()
                };

                await client.DeleteObjectsAsync(deleteRequest, cancellationToken);
                deleted += listResponse.S3Objects.Count;
            }

            continuationToken = listResponse.IsTruncated ? listResponse.NextContinuationToken : null;

        } while (continuationToken != null);

        logger.LogInformation("S3: {Count} objects deleted from bucket '{Bucket}'", deleted, bucket);
    }

    private AmazonS3Client CreateClient()
    {
        var accessKey = configuration["S3:AccessKey"] ?? string.Empty;
        var secretKey = configuration["S3:SecretKey"] ?? string.Empty;
        var region = configuration["S3:Region"] ?? "us-east-1";
        var serviceUrl = configuration["S3:ServiceUrl"];

        var credentials = new BasicAWSCredentials(accessKey, secretKey);
        var config = new AmazonS3Config
        {
            RegionEndpoint = RegionEndpoint.GetBySystemName(region)
        };

        if (!string.IsNullOrEmpty(serviceUrl))
        {
            config.ServiceURL = serviceUrl;
            config.ForcePathStyle = true;
        }

        return new AmazonS3Client(credentials, config);
    }
}
