using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;
using Vote.Application.Abstraction.Storage;

namespace Vote.Infrastructure.Storage;

public sealed class S3StorageService(
    IAmazonS3 s3Client,
    IOptions<S3Settings> options) : IS3StorageService
{
    private readonly S3Settings _settings = options.Value;

    public async Task<PresignedUploadResult> CreatePresignedImageUploadAsync(
        string objectKey,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_settings.BucketName))
            throw new InvalidOperationException("S3Settings:BucketName is not configured.");

        var expiresInSeconds = Math.Clamp(_settings.PresignedUrlExpirationSeconds, 60, 900);
        var expiresAt = DateTime.UtcNow.AddSeconds(expiresInSeconds);

        var request = new GetPreSignedUrlRequest
        {
            BucketName = _settings.BucketName,
            Key = objectKey,
            Verb = HttpVerb.PUT,
            ContentType = contentType,
            Expires = expiresAt,
            Protocol = ResolveProtocol(_settings.ServiceUrl)
        };

        var uploadUrl = await s3Client.GetPreSignedURLAsync(request);

        return new PresignedUploadResult(
            uploadUrl,
            objectKey,
            BuildFileUrl(objectKey),
            contentType,
            expiresAt,
            expiresInSeconds);
    }

    private string? BuildFileUrl(string objectKey)
    {
        if (!string.IsNullOrWhiteSpace(_settings.PublicBaseUrl))
            return $"{_settings.PublicBaseUrl.TrimEnd('/')}/{objectKey}";

        if (!string.IsNullOrWhiteSpace(_settings.ServiceUrl))
            return $"{_settings.ServiceUrl.TrimEnd('/')}/{_settings.BucketName}/{objectKey}";

        return $"https://{_settings.BucketName}.s3.{_settings.Region}.amazonaws.com/{objectKey}";
    }

    private static Protocol ResolveProtocol(string? serviceUrl) =>
        !string.IsNullOrWhiteSpace(serviceUrl) &&
        serviceUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            ? Protocol.HTTP
            : Protocol.HTTPS;
}
