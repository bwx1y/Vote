namespace Vote.Infrastructure.Storage;

public sealed class S3Settings
{
    public const string SectionName = "S3Settings";

    public string Region { get; init; } = "ap-southeast-1";
    public string? ServiceUrl { get; init; }
    public string? AccessKey { get; init; }
    public string? SecretKey { get; init; }
    public string BucketName { get; init; } = string.Empty;
    public string? PublicBaseUrl { get; init; }
    public int PresignedUrlExpirationSeconds { get; init; } = 300;
}
