namespace Lms.Domain.Common;

/// <summary>Base type for persisted aggregates. Timestamps are maintained by the persistence layer.</summary>
public abstract class Entity
{
    public int Id { get; protected set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
