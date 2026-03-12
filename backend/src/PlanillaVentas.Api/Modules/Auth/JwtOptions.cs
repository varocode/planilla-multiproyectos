namespace PlanillaVentas.Api.Modules.Auth;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; init; } = "PlanillaVentas";
    public string Audience { get; init; } = "PlanillaVentas.Web";
    public string Secret { get; init; } = "change-me-super-secret-key-with-32-char-min";
    public int ExpiryMinutes { get; init; } = 60;
}
