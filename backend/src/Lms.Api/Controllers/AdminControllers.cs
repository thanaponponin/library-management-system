using Lms.Api.Infrastructure;
using Lms.Application.Common.Models;
using Lms.Application.Features.Audit;
using Lms.Application.Features.Recommendations;
using Lms.Application.Features.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Api.Controllers;

[Authorize(Policy = Policies.Librarian)]
public sealed class UsersController(IUserService users) : ApiControllerBase
{
    [HttpGet]
    public Task<PagedResult<UserSummaryDto>> Search([FromQuery] UserSearchQuery query, CancellationToken ct) =>
        users.SearchAsync(query, ct);
}

[Authorize(Policy = Policies.Librarian)]
[Route("api/v{version:apiVersion}/audit-logs")]
public sealed class AuditLogsController(IAuditLogService auditLogs) : ApiControllerBase
{
    [HttpGet]
    public Task<PagedResult<AuditLogDto>> Search([FromQuery] AuditLogQuery query, CancellationToken ct) =>
        auditLogs.SearchAsync(query, ct);
}

public sealed class RecommendationsController(IRecommendationService recommendations) : ApiControllerBase
{
    /// <summary>Personalised suggestions based on your borrowing history.</summary>
    [HttpGet]
    public Task<IReadOnlyList<RecommendationDto>> Get([FromQuery] int take = 6, CancellationToken ct = default) =>
        recommendations.GetForCurrentUserAsync(take, ct);
}
