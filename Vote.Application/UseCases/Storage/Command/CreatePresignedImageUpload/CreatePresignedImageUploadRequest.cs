using System.Text.Json.Serialization;

namespace Vote.Application.UseCases.Storage.Command.CreatePresignedImageUpload;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CreatePresignedImageUploadRequest(string FileName, string? ContentType = null);
