using Microsoft.Extensions.Options;
using Vote.Application.Abstraction.Common.Context;
using Vote.Application.Abstraction.Persistence.Caching;
using Vote.WebApi.Common;
using Vote.WebApi.Common.Models;

namespace Vote.WebApi.Middleware;

public sealed class TenantResolutionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(
        HttpContext context,
        IRequestContext requestContext,
        IElectionSlugCache slugCache,
        IOptions<AppSettings> appSettings)
    {
        var settings = appSettings.Value;

        if (settings.BypassPortalValidation ||
            HttpMethods.IsOptions(context.Request.Method) ||
            !context.Request.Path.StartsWithSegments("/api"))
        {
            await next(context);
            return;
        }

        var slug = requestContext.CurrentSlug;
        if (string.IsNullOrWhiteSpace(slug))
        {
            await next(context);
            return;
        }

        var tenant = await slugCache.GetBySlugAsync(slug);
        if (tenant is not null)
        {
            context.Items[HttpRequestContext.ResolvedElectionIdItemKey] = tenant.Id;
        }

        await next(context);
    }
}