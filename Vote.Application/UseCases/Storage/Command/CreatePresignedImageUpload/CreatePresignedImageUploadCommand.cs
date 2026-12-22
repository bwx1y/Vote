using MediatR;
using Vote.Application.Abstraction.Storage;

namespace Vote.Application.UseCases.Storage.Command.CreatePresignedImageUpload;

public sealed record CreatePresignedImageUploadCommand(string FileName, string? ContentType)
    : IRequest<PresignedImageUploadResponse>;

public sealed class CreatePresignedImageUploadHandler(IS3StorageService storageService)
    : IRequestHandler<CreatePresignedImageUploadCommand, PresignedImageUploadResponse>
{
    private const string AllowedExtension = ".webp";
    private const string AllowedContentType = "image/webp";

    public async Task<PresignedImageUploadResponse> Handle(
        CreatePresignedImageUploadCommand request,
        CancellationToken cancellationToken)
    {
        var fileName = request.FileName?.Trim();
        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentException("fileName is required.");

        if (!string.Equals(Path.GetExtension(fileName), AllowedExtension, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Only .webp image files are allowed.");

        if (!string.IsNullOrWhiteSpace(request.ContentType) &&
            !string.Equals(request.ContentType.Trim(), AllowedContentType, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("contentType must be image/webp.");
        }

        // Server-generated key keeps extension locked to .webp and fits Candidate.PictureUrl (max 100 chars).
        var objectKey = $"candidates/{Guid.NewGuid():N}{AllowedExtension}";

        var result = await storageService.CreatePresignedImageUploadAsync(
            objectKey,
            AllowedContentType,
            cancellationToken);

        return new PresignedImageUploadResponse(
            result.UploadUrl,
            result.ObjectKey,
            result.FileUrl,
            "PUT",
            result.ContentType,
            result.ExpiresAt,
            result.ExpiresInSeconds);
    }
}
