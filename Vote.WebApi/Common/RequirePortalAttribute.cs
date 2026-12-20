using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;
using Vote.Application.Abstraction.Common.Context;
using Vote.WebApi.Common.Models;

namespace Vote.WebApi.Common;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequirePortalAttribute(PortalType requiredPortal)
    : Attribute, IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var services = context.HttpContext.RequestServices;
        var settings = services.GetRequiredService<IOptions<AppSettings>>().Value;

        if (settings.BypassPortalValidation)
            return;

        var requestContext = services.GetRequiredService<IRequestContext>();

        if (requiredPortal == PortalType.Admin)
        {
            if (requestContext.CurrentPortal != PortalType.Admin)
            {
                throw new KeyNotFoundException("Access denied. This endpoint is only available via the admin portal.");
            }

            return;
        }

        var slug = requestContext.CurrentSlug;
        if (requestContext.IsAdminPortal || string.IsNullOrWhiteSpace(slug))
        {
            throw new KeyNotFoundException("Access denied. This endpoint is only available via the election subdomain.");
        }

        if (requestContext.CurrentPortal != PortalType.Voter || requestContext.CurrentElectionId != Guid.Empty)
        {
            throw new KeyNotFoundException($"The selection with the subdomain '{slug}' was not found.");
        }
    }
}