namespace SearchRobot.Infrastructure.Storage.Options;

public class S3Options
{
    public const string SectionName = "S3";

    public string BucketName { get; init; } = "crawler-html";
    public string AccessKey { get; init; } = string.Empty;
    public string SecretKey { get; init; } = string.Empty;
    public string Region { get; init; } = "us-east-1";

    /// <summary>
    /// Для MinIO или другого S3-совместимого хранилища.
    /// Если пусто — используется AWS S3.
    /// </summary>
    public string? ServiceUrl { get; init; }
}
