using Lms.Application.Common.Models;
using Lms.Domain.Entities;
using Lms.Domain.Enums;

namespace Lms.Application.Features.Users;

public sealed record UserDto(int Id, string Username, string Email, string FullName, UserRole Role, bool IsActive,
    DateTime CreatedAt);

public sealed record UserSummaryDto(int Id, string Username, string Email, string FullName, UserRole Role,
    bool IsActive, int ActiveLoans);

public sealed record UserSearchQuery : PageQuery
{
    public string? Search { get; init; }
    public UserRole? Role { get; init; }
}

public static class UserMappings
{
    public static UserDto ToDto(this User user) =>
        new(user.Id, user.Username, user.Email, user.FullName, user.Role, user.IsActive, user.CreatedAt);
}
