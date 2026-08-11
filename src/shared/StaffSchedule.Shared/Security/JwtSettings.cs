namespace StaffSchedule.Shared.Security;

/// <summary>
/// Signing/validation settings shared by every service so a token minted by the
/// Employee service is accepted by the gateway, Schedule and Reporting services.
/// </summary>
public class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "StaffSchedule.Employee.Api";
    public string Audience { get; set; } = "StaffSchedule.Client";

    /// <summary>Symmetric signing key. Must be at least 32 characters.</summary>
    public string Key { get; set; } = string.Empty;

    public int ExpiryMinutes { get; set; } = 480;
}
