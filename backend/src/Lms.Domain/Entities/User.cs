using Lms.Domain.Common;
using Lms.Domain.Enums;

namespace Lms.Domain.Entities;

public class User : Entity
{
    private User() { } // EF Core

    public User(string username, string email, string fullName, UserRole role)
    {
        Username = username.Trim();
        Email = email.Trim().ToLowerInvariant();
        FullName = fullName.Trim();
        Role = role;
        IsActive = true;
    }

    public string Username { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public UserRole Role { get; private set; }
    public bool IsActive { get; private set; }

    public ICollection<Loan> Loans { get; private set; } = new List<Loan>();

    public void SetPasswordHash(string passwordHash) => PasswordHash = passwordHash;

    public void Deactivate() => IsActive = false;
}
