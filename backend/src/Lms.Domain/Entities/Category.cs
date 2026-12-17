using Lms.Domain.Common;

namespace Lms.Domain.Entities;

public class Category : Entity
{
    private Category() { }

    public Category(string name, string? description = null)
    {
        Name = name.Trim();
        Description = description?.Trim();
    }

    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
}
