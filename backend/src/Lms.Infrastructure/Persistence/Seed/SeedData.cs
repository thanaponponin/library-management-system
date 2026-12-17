using Lms.Domain.Enums;

namespace Lms.Infrastructure.Persistence.Seed;

/// <summary>Demo data for local development. Passwords here are for the local demo accounts only.</summary>
internal static class SeedData
{
    public sealed record CategorySeed(string Name, string Description);
    public sealed record ShelfSeed(string Code, string Location, string Description);
    public sealed record UserSeed(string Username, string Email, string FullName, UserRole Role, string Password);
    public sealed record BookSeed(string Isbn, string Title, string Author, string Publisher, int Year, string Category,
        string Shelf, int Copies, string? Description = null);

    public static readonly CategorySeed[] Categories =
    [
        new("Technology", "Software engineering, programming and computing"),
        new("Science", "Popular science, physics, biology and the cosmos"),
        new("Fiction", "Literary and contemporary fiction"),
        new("Classics", "Enduring works of literature"),
        new("Science Fiction & Fantasy", "Speculative fiction and fantasy worlds"),
        new("History", "History and anthropology"),
        new("Business", "Entrepreneurship, management and economics"),
        new("Psychology & Self-Help", "Behaviour, habits and decision making"),
    ];

    public static readonly ShelfSeed[] Shelves =
    [
        new("A-01", "Floor 1 · Zone A", "Technology"),
        new("A-02", "Floor 1 · Zone A", "Technology (overflow)"),
        new("B-01", "Floor 1 · Zone B", "Science and History"),
        new("C-01", "Floor 2 · Zone C", "Fiction and Classics"),
        new("C-02", "Floor 2 · Zone C", "Science Fiction & Fantasy"),
        new("D-01", "Floor 2 · Zone D", "Business and Psychology"),
    ];

    public static readonly UserSeed[] Users =
    [
        new("librarian", "librarian@lms.local", "Lisa Librarian", UserRole.Librarian, "Librarian@123"),
        new("member", "member@lms.local", "Mark Member", UserRole.Member, "Member@123"),
        new("jane", "jane@lms.local", "Jane Reader", UserRole.Member, "Member@123"),
    ];

    public static readonly BookSeed[] Books =
    [
        new("9780132350884", "Clean Code", "Robert C. Martin", "Prentice Hall", 2008, "Technology", "A-01", 3,
            "A handbook of agile software craftsmanship."),
        new("9780134494166", "Clean Architecture", "Robert C. Martin", "Prentice Hall", 2017, "Technology", "A-01", 2,
            "A craftsman's guide to software structure and design."),
        new("9780201616224", "The Pragmatic Programmer", "Andrew Hunt, David Thomas", "Addison-Wesley", 1999, "Technology", "A-01", 2),
        new("9780201633610", "Design Patterns", "Erich Gamma, Richard Helm, Ralph Johnson, John Vlissides", "Addison-Wesley", 1994,
            "Technology", "A-02", 2, "Elements of reusable object-oriented software."),
        new("9780134757599", "Refactoring", "Martin Fowler", "Addison-Wesley", 2018, "Technology", "A-02", 1,
            "Improving the design of existing code (2nd edition)."),
        new("9780321125217", "Domain-Driven Design", "Eric Evans", "Addison-Wesley", 2003, "Technology", "A-02", 1,
            "Tackling complexity in the heart of software."),
        new("9780062316097", "Sapiens", "Yuval Noah Harari", "Harper", 2015, "History", "B-01", 2,
            "A brief history of humankind."),
        new("9780553380163", "A Brief History of Time", "Stephen Hawking", "Bantam", 1998, "Science", "B-01", 2),
        new("9780345539434", "Cosmos", "Carl Sagan", "Ballantine Books", 2013, "Science", "B-01", 1),
        new("9780198788607", "The Selfish Gene", "Richard Dawkins", "Oxford University Press", 2016, "Science", "B-01", 1),
        new("9780451524935", "1984", "George Orwell", "Signet Classic", 1961, "Classics", "C-01", 3),
        new("9780060935467", "To Kill a Mockingbird", "Harper Lee", "Harper Perennial", 2006, "Classics", "C-01", 2),
        new("9780743273565", "The Great Gatsby", "F. Scott Fitzgerald", "Scribner", 2004, "Classics", "C-01", 2),
        new("9780141439518", "Pride and Prejudice", "Jane Austen", "Penguin Classics", 2002, "Classics", "C-01", 1),
        new("9780441172719", "Dune", "Frank Herbert", "Ace", 1990, "Science Fiction & Fantasy", "C-02", 2),
        new("9780547928227", "The Hobbit", "J.R.R. Tolkien", "Houghton Mifflin Harcourt", 2012, "Science Fiction & Fantasy", "C-02", 2),
        new("9780553293357", "Foundation", "Isaac Asimov", "Bantam Spectra", 1991, "Science Fiction & Fantasy", "C-02", 1),
        new("9780374533557", "Thinking, Fast and Slow", "Daniel Kahneman", "Farrar, Straus and Giroux", 2013,
            "Psychology & Self-Help", "D-01", 2),
        new("9780735211292", "Atomic Habits", "James Clear", "Avery", 2018, "Psychology & Self-Help", "D-01", 3),
        new("9780307887894", "The Lean Startup", "Eric Ries", "Crown Business", 2011, "Business", "D-01", 1),
    ];
}
