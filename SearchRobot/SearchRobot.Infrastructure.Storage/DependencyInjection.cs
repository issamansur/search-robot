using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SearchRobot.Infrastructure.Storage.Options;

namespace SearchRobot.Infrastructure.Storage;

public static class DependencyInjection
{
    public static void AddHtmlStorage(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(S3Options.SectionName);
        var s3Options = section.Get<S3Options>() ?? new S3Options();

        services.AddOptions<S3Options>()
            .Bind(section)
            .ValidateOnStart();

        services.AddSingleton<IAmazonS3>(_ =>
        {
            var credentials = new BasicAWSCredentials(s3Options.AccessKey, s3Options.SecretKey);
            var config = new AmazonS3Config
            {
                RegionEndpoint = RegionEndpoint.GetBySystemName(s3Options.Region)
            };

            // MinIO или другой S3-совместимый сервис
            if (!string.IsNullOrEmpty(s3Options.ServiceUrl))
            {
                config.ServiceURL = s3Options.ServiceUrl;
                config.ForcePathStyle = true;
            }

            return new AmazonS3Client(credentials, config);
        });

        services.AddSingleton<IHtmlStorage, S3HtmlStorage>();
    }
}
