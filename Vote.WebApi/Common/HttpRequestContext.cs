using Microsoft.Extensions.Options;
using Vote.Application.Abstraction.Common.Context;
using Vote.WebApi.Common;
using Vote.WebApi.Common.Models;

namespace Vote.WebApi.Common;

public sealed class HttpRequestContext(IHttpContextAccessor httpContextAccessor, IOptions<AppSettings> appSettings): IRequestContext
{
    public const string ResolvedElectionIdItemKey = "ResolvedElectionId";
    private readonly DomainSettings _domain = appSettings.Value.Domain;

    public bool IsAdminPortal
    {
        get
        {
            if (string.IsNullOrWhiteSpace(_domain.Admin))
                return false;

            var subdomain = ResolveSubdomain();
            return string.Equals(_domain.Admin, subdomain, StringComparison.OrdinalIgnoreCase);
        }
    }
    
    public string? CurrentSlug
    {
        get
        {
            var subdomain = ResolveSubdomain();
            if (string.IsNullOrWhiteSpace(subdomain) ||
                string.Equals(subdomain, _domain.Admin, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return subdomain;
        }
    }

    public Guid CurrentElectionId => httpContextAccessor.HttpContext?
        .Items.TryGetValue(ResolvedElectionIdItemKey, out var value) == true && value is Guid electionId
        ? electionId : Guid.Empty;

    public PortalType? CurrentPortal
    {
        get
        {
            if (IsAdminPortal) return PortalType.Admin;
            
            return CurrentElectionId != Guid.Empty ? PortalType.Voter : null;
        }
    }

    private string? ResolveSubdomain()
    {
        var httpContext = httpContextAccessor.HttpContext;
        if (httpContext is null) return null;

        var origin = httpContext.Request.Headers.Origin.ToString();
        var rawSource = !string.IsNullOrWhiteSpace(origin)
            ? origin
            : httpContext.Request.Headers.Referer.ToString();
        
        var host = !string.IsNullOrWhiteSpace(rawSource)
            ? (Uri.TryCreate(rawSource, UriKind.Absolute, out var uri) ? uri.Host : null)
            : httpContext.Request.Host.Host;

        return ExtractSubdomain(host, _domain.Base);
    }
    
    private static string? ExtractSubdomain(string? host, string baseDomain)
    {
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(baseDomain))
            return null;

        var suffix = "." + baseDomain.TrimStart('.');
        if (!host.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            return null;

        var subdomain = host[..^suffix.Length].ToLowerInvariant();
        return string.IsNullOrWhiteSpace(subdomain) || subdomain.Contains('.')
            ? null
            : subdomain;
    }
}