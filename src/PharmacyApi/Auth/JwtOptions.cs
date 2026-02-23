namespace PharmacyApi.Auth;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Secret { get; set; } = string.Empty;
    public string Issuer { get; set; } = "PharmacyApi";
    public string Audience { get; set; } = "PharmacyApiClient";
    public int ExpirationMinutes { get; set; } = 120;
}
