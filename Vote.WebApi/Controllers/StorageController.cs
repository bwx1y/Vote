using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vote.Application.Abstraction.Common.Context;
using Vote.Application.UseCases.Storage.Command.CreatePresignedImageUpload;
using Vote.Domain.Enums;
using Vote.WebApi.Common;
using Vote.WebApi.Common.Models;

namespace Vote.WebApi.Controllers;

[Route("api/storage")]
[ApiController]
[RequirePortal(PortalType.Admin)]
[Authorize(Roles = $"{nameof(AdminRole.Admin)},{nameof(AdminRole.SuperAdmin)}")]
public sealed class StorageController(IMediator mediator) : ControllerBase
{
    [HttpPost("presigned-image")]
    [EndpointSummary("Create presigned S3 upload URL for .webp image")]
    [EndpointDescription("Only .webp files with content type image/webp are accepted. Generates a short-lived S3 PUT presigned URL. Admin portal only.")]
    public async Task<ApiResponse<PresignedImageUploadResponse>> CreatePresignedImageUpload(
        [FromBody] CreatePresignedImageUploadRequest request,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new CreatePresignedImageUploadCommand(request.FileName, request.ContentType),
            cancellationToken);

        return ApiResponse<PresignedImageUploadResponse>.Ok(result);
    }
}
