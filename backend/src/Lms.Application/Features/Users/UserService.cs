using FluentValidation;
using Lms.Application.Abstractions.Persistence;
using Lms.Application.Common.Models;
using Lms.Application.Common.Validation;

namespace Lms.Application.Features.Users;

public interface IUserService
{
    Task<PagedResult<UserSummaryDto>> SearchAsync(UserSearchQuery query, CancellationToken ct = default);
}

public sealed class UserSearchQueryValidator : AbstractValidator<UserSearchQuery>
{
    public UserSearchQueryValidator()
    {
        this.ApplyPagingRules();
        RuleFor(x => x.Search).MaximumLength(100);
    }
}

internal sealed class UserService(IUserRepository users, IValidator<UserSearchQuery> validator) : IUserService
{
    public async Task<PagedResult<UserSummaryDto>> SearchAsync(UserSearchQuery query, CancellationToken ct = default)
    {
        await validator.EnsureValidAsync(query, ct);
        var page = await users.SearchAsync(query, ct);
        return page.Map(x => new UserSummaryDto(x.User.Id, x.User.Username, x.User.Email, x.User.FullName,
            x.User.Role, x.User.IsActive, x.ActiveLoans));
    }
}
