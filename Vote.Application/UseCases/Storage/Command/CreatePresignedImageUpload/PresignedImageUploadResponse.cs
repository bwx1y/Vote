namespace Vote.Application.UseCases.Storage.Command.CreatePresignedImageUpload;

public sealed record PresignedImageUploadResponse(
    string UploadUrl,
    string ObjectKey,
    string? FileUrl,
    string Method,
    string ContentType,
    DateTime ExpiresAt,
    int ExpiresInSeconds);
