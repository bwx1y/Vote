using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Vote.Domain.ValueObjects;

namespace Vote.Application.UseCases.Elections.Common;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ElectionPortalSettingsInput(
    [property: JsonPropertyName("portal_title")] string PortalTitle,
    [property: JsonPropertyName("login_subtitle")] string? LoginSubtitle = null,
    [property: JsonPropertyName("logo_url")] string? LogoUrl = null,
    [property: JsonPropertyName("favicon_url")] string? FaviconUrl = null,
    [property: JsonPropertyName("theme_preset")] string? ThemePreset = null,
    [property: JsonPropertyName("custom_primary_hex")] string? CustomPrimaryHex = null,
    [property: JsonPropertyName("border_radius")] string? BorderRadius = null,
    [property: JsonPropertyName("default_mode")] string? DefaultMode = null,
    [property: JsonPropertyName("support_contact")] string? SupportContact = null)
{
    public ElectionPortalSettings ToDomain() => ElectionPortalSettings.Create(
        PortalTitle,
        LoginSubtitle,
        LogoUrl,
        FaviconUrl,
        ThemePreset,
        CustomPrimaryHex,
        BorderRadius,
        DefaultMode,
        SupportContact);
}

internal static partial class ElectionValidation
{
    public static string RequireTitle(string? value)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrWhiteSpace(trimmed) || trimmed.Length > 150)
            throw new ArgumentException("title must contain 1 to 150 characters.");

        return trimmed;
    }

    public static string RequireSlug(string? value)
    {
        var normalized = value?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(normalized) || normalized.Length > 50 || !SlugRegex().IsMatch(normalized))
            throw new ArgumentException("slug must be 1 to 50 lowercase alphanumeric characters or hyphens.");

        return normalized;
    }

    public static void EnsureValidSchedule(DateTime startAt, DateTime endAt)
    {
        if (endAt <= startAt)
            throw new ArgumentException("endAt must be later than startAt.");
    }

    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    private static partial Regex SlugRegex();
}
