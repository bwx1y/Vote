using System.ComponentModel.DataAnnotations;

namespace Vote.WebApi.Common.Models;

public sealed class DomainSettings
{
    public string Base { get; init; } = string.Empty;
    public string Admin { get; init; } = string.Empty;
}

public sealed class AppSettings
{
    public const string SectionName = "AppSettings";

    [Required(ErrorMessage = "AppSettings:BaseDomain is required.")]
    public DomainSettings Domain { get; init; } = new();

    public bool BypassPortalValidation { get; init; }

    public string[] AllowedOrigins { get; init; } = [];
}