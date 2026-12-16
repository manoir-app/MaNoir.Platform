namespace MaNoir.Core.AdminUi.Hosting;

/// <summary>
/// Settings used by a domain module to validate the user tokens issued by the Core.
/// They must match the Core API settings (same section, same signing key).
/// </summary>
public sealed class DomainAuthenticationOptions
{
    public const string ConfigurationSectionName = "MaNoir:Authentication:UsersJwt";
    public const string SigningKeyEnvironmentVariable = "HOMEAUTOMATION_AUTH_JWT_SIGNING_KEY";
    public const string DevelopmentSigningKey = "development-only-manoir-users-jwt-signing-key-2026";

    /// <summary>Gets or sets the expected token issuer.</summary>
    public string Issuer { get; set; } = "manoir.core";

    /// <summary>Gets or sets the expected token audience.</summary>
    public string Audience { get; set; } = "manoir.core.users";

    /// <summary>Gets or sets the shared JWT signing key (32 characters minimum).</summary>
    public string SigningKey { get; set; }

    /// <summary>Gets or sets the cookie that carries the user token when no bearer header is sent.</summary>
    public string CookieName { get; set; } = "manoir_users_access_token";
}
