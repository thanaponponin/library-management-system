using Lms.Domain.Entities;
using Lms.Domain.Enums;

namespace Lms.Application.Abstractions.Security;

/// <summary>The authenticated caller, resolved by the presentation layer from the access token.</summary>
public interface ICurrentUser
{
    int? UserId { get; }
    string? Username { get; }
    UserRole? Role { get; }
    bool IsAuthenticated => UserId.HasValue;
    bool IsLibrarian => Role == UserRole.Librarian;

    int RequireUserId() => UserId ?? throw new Common.Exceptions.ForbiddenException("Authentication is required.");
}

public interface IPasswordHasher
{
    string Hash(User user, string password);
    bool Verify(User user, string hashedPassword, string providedPassword);
}

public sealed record AccessToken(string Token, DateTime ExpiresAt);

public interface ITokenService
{
    AccessToken CreateToken(User user);
}
