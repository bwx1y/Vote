using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Vote.Domain.ValueObjects;

public sealed partial record ElectionPortalSettings
{
    public const string DefaultThemePreset = "indigo";
    public const string DefaultBorderRadius = "0.5rem";
    public const string DefaultThemeMode = "dark";

    [JsonPropertyName("portal_title")]
    public string PortalTitle { get; init; } = string.Empty;

    [JsonPropertyName("login_subtitle")]
    public string? LoginSubtitle { get; init; }

    [JsonPropertyName("logo_url")]
    public string? LogoUrl { get; init; }

    [JsonPropertyName("favicon_url")]
    public string? FaviconUrl { get; init; }

    [JsonPropertyName("theme_preset")]
    public string ThemePreset { get; init; } = DefaultThemePreset;

    [JsonPropertyName("custom_primary_hex")]
    public string? CustomPrimaryHex { get; init; }

    [JsonPropertyName("border_radius")]
    public string BorderRadius { get; init; } = DefaultBorderRadius;

    [JsonPropertyName("default_mode")]
    public string DefaultMode { get; init; } = DefaultThemeMode;

    [JsonPropertyName("support_contact")]
    public string? SupportContact { get; init; }

    public ElectionPortalSettings()
    {
    }

    public static ElectionPortalSettings Create(
        string portalTitle,
        string? loginSubtitle = null,
        string? logoUrl = null,
        string? faviconUrl = null,
        string? themePreset = null,
        string? customPrimaryHex = null,
        string? borderRadius = null,
        string? defaultMode = null,
        string? supportContact = null)
    {
        var normalizedHex = NormalizeOptional(customPrimaryHex, "custom_primary_hex", 7);
        if (normalizedHex is not null && !HexColorRegex().IsMatch(normalizedHex))
            throw new ArgumentException("custom_primary_hex must be a 7-character hex color like #4F46E5.");

        return new ElectionPortalSettings
        {
            PortalTitle = RequireText(portalTitle, "portal_title", 120),
            LoginSubtitle = NormalizeOptional(loginSubtitle, "login_subtitle", 255),
            LogoUrl = NormalizeOptional(logoUrl, "logo_url", 500),
            FaviconUrl = NormalizeOptional(faviconUrl, "favicon_url", 500),
            ThemePreset = NormalizeWithDefault(themePreset, DefaultThemePreset, "theme_preset", 32),
            CustomPrimaryHex = normalizedHex,
            BorderRadius = NormalizeWithDefault(borderRadius, DefaultBorderRadius, "border_radius", 16),
            DefaultMode = NormalizeWithDefault(defaultMode, DefaultThemeMode, "default_mode", 10),
            SupportContact = NormalizeOptional(supportContact, "support_contact", 255)
        };
    }

    private static string RequireText(string? value, string field, int maxLength)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrWhiteSpace(trimmed) || trimmed.Length > maxLength)
            throw new ArgumentException($"{field} must contain 1 to {maxLength} characters.");

        return trimmed;
    }

    private static string NormalizeWithDefault(string? value, string defaultValue, string field, int maxLength)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
            return defaultValue;

        if (trimmed.Length > maxLength)
            throw new ArgumentException($"{field} must contain at most {maxLength} characters.");

        return trimmed;
    }

    private static string? NormalizeOptional(string? value, string field, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new ArgumentException($"{field} must contain at most {maxLength} characters.");

        return trimmed;
    }

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")]
    private static partial Regex HexColorRegex();
}
