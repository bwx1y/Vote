namespace Vote.Application.Abstraction.Storage;

public sealed record PresignedUploadResult(
    string UploadUrl,
    string ObjectKey,
    string? FileUrl,
    string ContentType,
    DateTime ExpiresAt,
    int ExpiresInSeconds);

public interface IS3StorageService
{
    Task<PresignedUploadResult> CreatePresignedImageUploadAsync(
        string objectKey,
        string contentType,
        CancellationToken cancellationToken = default);
}
