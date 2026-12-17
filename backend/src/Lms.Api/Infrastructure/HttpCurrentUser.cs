using Lms.Application.Abstractions.Security;
using Lms.Domain.Enums;
using Lms.Infrastructure.Security;

namespace Lms.Api.Infrastructure;

/// <summary>Reads the caller's identity from the validated JWT on the current request.</summary>
internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private System.Security.Claims.ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public int? UserId => int.TryParse(Principal?.FindFirst(LmsClaimTypes.UserId)?.Value, out var id) ? id : null;

    public string? Username => Principal?.FindFirst(LmsClaimTypes.Username)?.Value;

    public UserRole? Role => Enum.TryParse<UserRole>(Principal?.FindFirst(LmsClaimTypes.Role)?.Value, out var role) ? role : null;
}
