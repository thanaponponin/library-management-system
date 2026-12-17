using System.ComponentModel.DataAnnotations;

namespace Lms.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required] public string Issuer { get; init; } = "lms-api";
    [Required] public string Audience { get; init; } = "lms-client";

    /// <summary>HMAC-SHA256 key; at least 32 bytes. Supplied via user secrets / environment in real deployments.</summary>
    [Required, MinLength(32)] public string SigningKey { get; init; } = string.Empty;

    [Range(5, 24 * 60)] public int ExpiryMinutes { get; init; } = 120;
}
