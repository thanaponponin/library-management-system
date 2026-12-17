using FluentValidation;
using Lms.Application.Abstractions.Persistence;
using Lms.Application.Abstractions.Security;
using Lms.Application.Common.Exceptions;
using Lms.Application.Common.Validation;
using Lms.Application.Features.Users;
using Lms.Domain.Entities;
using Lms.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Lms.Application.Features.Auth;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<UserDto> GetCurrentUserAsync(CancellationToken ct = default);
}

internal sealed class AuthService(
    IUserRepository users,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    ICurrentUser currentUser,
    IValidator<RegisterRequest> registerValidator,
    IValidator<LoginRequest> loginValidator,
    ILogger<AuthService> logger) : IAuthService
{
    /// <summary>Self-registration always creates a Member; librarians are provisioned by administrators.</summary>
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        await registerValidator.EnsureValidAsync(request, ct);

        if (await users.UsernameExistsAsync(request.Username, ct))
            throw new ConflictException($"Username '{request.Username}' is already taken.");
        if (await users.EmailExistsAsync(request.Email, ct))
            throw new ConflictException($"Email '{request.Email}' is already registered.");

        var user = new User(request.Username, request.Email, request.FullName, UserRole.Member);
        user.SetPasswordHash(passwordHasher.Hash(user, request.Password));
        users.Add(user);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("New member registered: {Username} (Id {UserId})", user.Username, user.Id);
        return CreateResponse(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        await loginValidator.EnsureValidAsync(request, ct);

        var user = await users.GetByUsernameOrEmailAsync(request.UsernameOrEmail, ct);
        // Same error for unknown user and wrong password, so accounts cannot be enumerated.
        if (user is null || !user.IsActive || !passwordHasher.Verify(user, user.PasswordHash, request.Password))
        {
            logger.LogWarning("Failed login attempt for {Login}", request.UsernameOrEmail);
            throw new AuthenticationFailedException();
        }

        logger.LogInformation("User {Username} signed in", user.Username);
        return CreateResponse(user);
    }

    public async Task<UserDto> GetCurrentUserAsync(CancellationToken ct = default)
    {
        var id = currentUser.RequireUserId();
        var user = await users.GetByIdAsync(id, ct) ?? throw new NotFoundException("User", id);
        return user.ToDto();
    }

    private AuthResponse CreateResponse(User user)
    {
        var token = tokenService.CreateToken(user);
        return new AuthResponse(token.Token, token.ExpiresAt, user.ToDto());
    }
}
