using Lms.Domain.Common;

namespace Lms.Domain.Entities;

/// <summary>A physical location in the library where books are kept.</summary>
public class Shelf : Entity
{
    private Shelf() { }

    public Shelf(string code, string location, string? description = null)
    {
        Code = code.Trim().ToUpperInvariant();
        Location = location.Trim();
        Description = description?.Trim();
    }

    public string Code { get; private set; } = string.Empty;
    public string Location { get; private set; } = string.Empty;
    public string? Description { get; private set; }
}
