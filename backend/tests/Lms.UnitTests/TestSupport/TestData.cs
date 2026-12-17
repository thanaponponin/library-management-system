using System.Reflection;
using Lms.Domain.Common;
using Lms.Domain.Entities;
using Lms.Domain.Enums;

namespace Lms.UnitTests.TestSupport;

internal static class TestData
{
    public static readonly DateTime Now = new(2026, 6, 1, 10, 0, 0, DateTimeKind.Utc);

    public static T WithId<T>(this T entity, int id) where T : Entity
    {
        typeof(Entity).GetProperty(nameof(Entity.Id), BindingFlags.Public | BindingFlags.Instance)!
            .SetValue(entity, id);
        return entity;
    }

    public static User Member(int id = 10, string username = "member") =>
        new User(username, $"{username}@test.local", $"Member {id}", UserRole.Member).WithId(id);

    public static User Librarian(int id = 1) =>
        new User("librarian", "librarian@test.local", "The Librarian", UserRole.Librarian).WithId(id);

    public static Book Book(int id = 100, int copies = 1, string author = "Author A", int categoryId = 1,
        string title = "Some Book") =>
        new Book("9780132350884", title, author, "Publisher", 2008, categoryId, 1, copies).WithId(id);
}

internal sealed class FixedClock(DateTime now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(now);
}
