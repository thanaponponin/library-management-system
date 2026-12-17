using Lms.Application.Features.Users;

namespace Lms.Application.Features.Auth;

public sealed record RegisterRequest(string Username, string Email, string FullName, string Password);

public sealed record LoginRequest(string UsernameOrEmail, string Password);

public sealed record AuthResponse(string AccessToken, DateTime ExpiresAt, UserDto User);
