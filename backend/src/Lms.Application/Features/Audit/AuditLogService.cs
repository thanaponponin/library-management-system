using FluentValidation;
using Lms.Application.Abstractions.Persistence;
using Lms.Application.Common.Models;
using Lms.Application.Common.Validation;

namespace Lms.Application.Features.Audit;

public sealed record AuditLogDto(long Id, DateTime Timestamp, int? UserId, string? Username, string Action,
    string EntityType, string EntityId, string? Changes);

public sealed record AuditLogQuery : PageQuery
{
    public string? EntityType { get; init; }
    public string? EntityId { get; init; }
    public int? UserId { get; init; }
}

public sealed class AuditLogQueryValidator : AbstractValidator<AuditLogQuery>
{
    public AuditLogQueryValidator()
    {
        this.ApplyPagingRules();
        RuleFor(x => x.EntityType).MaximumLength(100);
        RuleFor(x => x.EntityId).MaximumLength(50);
    }
}

public interface IAuditLogService
{
    Task<PagedResult<AuditLogDto>> SearchAsync(AuditLogQuery query, CancellationToken ct = default);
}

internal sealed class AuditLogService(IAuditLogRepository auditLogs, IValidator<AuditLogQuery> validator) : IAuditLogService
{
    public async Task<PagedResult<AuditLogDto>> SearchAsync(AuditLogQuery query, CancellationToken ct = default)
    {
        await validator.EnsureValidAsync(query, ct);
        var page = await auditLogs.SearchAsync(query, ct);
        return page.Map(a => new AuditLogDto(a.Id, a.Timestamp, a.UserId, a.Username, a.Action, a.EntityType,
            a.EntityId, a.Changes));
    }
}
