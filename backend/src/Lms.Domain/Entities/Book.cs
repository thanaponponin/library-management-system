using Lms.Domain.Common;
using Lms.Domain.Enums;
using Lms.Domain.Exceptions;

namespace Lms.Domain.Entities;

/// <summary>
/// A title in the inventory. A book may have several physical copies; availability is tracked
/// with <see cref="AvailableCopies"/> and guarded by an optimistic concurrency token so that two
/// people can never borrow the last copy at the same time.
/// </summary>
public class Book : Entity
{
    private Book() { }

    public Book(string isbn, string title, string author, string publisher, int publicationYear,
        int categoryId, int shelfId, int totalCopies, string? description = null)
    {
        UpdateDetails(isbn, title, author, publisher, publicationYear, categoryId, shelfId, description);
        if (totalCopies < 1) throw new DomainException("A book must have at least one copy.", "invalid_copies");
        TotalCopies = totalCopies;
        AvailableCopies = totalCopies;
    }

    public string Isbn { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string Author { get; private set; } = string.Empty;
    public string Publisher { get; private set; } = string.Empty;
    public int PublicationYear { get; private set; }
    public string? Description { get; private set; }

    public int CategoryId { get; private set; }
    public Category? Category { get; private set; }

    public int ShelfId { get; private set; }
    public Shelf? Shelf { get; private set; }

    public int TotalCopies { get; private set; }
    public int AvailableCopies { get; private set; }

    /// <summary>Soft delete keeps the borrowing history intact after a book leaves the inventory.</summary>
    public bool IsDeleted { get; private set; }

    public Guid ConcurrencyStamp { get; private set; } = Guid.NewGuid();

    public ICollection<Loan> Loans { get; private set; } = new List<Loan>();

    public AvailabilityStatus AvailabilityStatus =>
        AvailableCopies > 0 ? AvailabilityStatus.Available : AvailabilityStatus.Unavailable;

    public int CopiesOnLoan => TotalCopies - AvailableCopies;

    public void UpdateDetails(string isbn, string title, string author, string publisher, int publicationYear,
        int categoryId, int shelfId, string? description)
    {
        Isbn = NormalizeIsbn(isbn);
        Title = title.Trim();
        Author = author.Trim();
        Publisher = publisher.Trim();
        PublicationYear = publicationYear;
        CategoryId = categoryId;
        ShelfId = shelfId;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        Touch();
    }

    public void AssignToShelf(int shelfId)
    {
        ShelfId = shelfId;
        Touch();
    }

    public void SetTotalCopies(int totalCopies)
    {
        if (totalCopies < 1)
            throw new DomainException("A book must have at least one copy.", "invalid_copies");
        if (totalCopies < CopiesOnLoan)
            throw new DomainException(
                $"Cannot reduce copies to {totalCopies}: {CopiesOnLoan} copies are currently on loan.", "copies_on_loan");

        AvailableCopies = totalCopies - CopiesOnLoan;
        TotalCopies = totalCopies;
        Touch();
    }

    public void CheckOut()
    {
        if (IsDeleted) throw new DomainException("This book has been removed from the inventory.", "book_removed");
        if (AvailableCopies <= 0) throw new DomainException($"'{Title}' is not available for borrowing.", "book_unavailable");
        AvailableCopies--;
        Touch();
    }

    public void CheckIn()
    {
        if (AvailableCopies >= TotalCopies)
            throw new DomainException("All copies of this book are already in the library.", "invalid_return");
        AvailableCopies++;
        Touch();
    }

    public void Remove()
    {
        if (CopiesOnLoan > 0)
            throw new DomainException("A book cannot be removed while copies are on loan.", "copies_on_loan");
        IsDeleted = true;
        Touch();
    }

    public static string NormalizeIsbn(string isbn) =>
        new(isbn.Where(c => char.IsDigit(c) || c is 'X' or 'x').Select(char.ToUpperInvariant).ToArray());

    private void Touch() => ConcurrencyStamp = Guid.NewGuid();
}
