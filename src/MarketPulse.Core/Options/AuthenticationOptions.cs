namespace MarketPulse.Core.Options;

public sealed class AuthenticationOptions
{
    public string JwtIssuer { get; set; } = "MarketPulse.AI";

    public string JwtAudience { get; set; } = "MarketPulse.Dashboard";

    /// <summary>
    /// Symmetric signing key for local JWT bearer tokens. Override in user secrets for shared environments.
    /// </summary>
    public string JwtSigningKey { get; set; } = "MarketPulse-Local-Development-Signing-Key-Change-Me";

    public bool EnableDevelopmentTokenEndpoint { get; set; } = true;
}