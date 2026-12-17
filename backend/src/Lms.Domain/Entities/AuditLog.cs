namespace Lms.Domain.Entities;

/// <summary>Append-only record of a change to a tracked entity, written automatically on save.</summary>
public class AuditLog
{
    public long Id { get; set; }
    public DateTime Timestamp { get; set; }
    public int? UserId { get; set; }
    public string? Username { get; set; }
    public string Action { get; set; } = string.Empty;      // Created | Updated | Deleted
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string? Changes { get; set; }                     // JSON of changed properties
}
