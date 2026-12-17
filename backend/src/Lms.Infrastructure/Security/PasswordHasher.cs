using Lms.Domain.Entities;
using AspNetPasswordHasher = Microsoft.AspNetCore.Identity.PasswordHasher<Lms.Domain.Entities.User>;
using PasswordVerificationResult = Microsoft.AspNetCore.Identity.PasswordVerificationResult;

namespace Lms.Infrastructure.Security;

/// <summary>Adapter over ASP.NET Core Identity's hasher (PBKDF2 with HMAC-SHA512, salted, 100k iterations).</summary>
internal sealed class PasswordHasher : Application.Abstractions.Security.IPasswordHasher
{
    private readonly AspNetPasswordHasher _inner = new();

    public string Hash(User user, string password) => _inner.HashPassword(user, password);

    public bool Verify(User user, string hashedPassword, string providedPassword) =>
        _inner.VerifyHashedPassword(user, hashedPassword, providedPassword) is
            PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
}
