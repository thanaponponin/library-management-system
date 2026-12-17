using Lms.Application.Common.Models;
using Lms.Domain.Entities;
using Lms.Domain.Enums;

namespace Lms.Application.Features.Books;

public sealed record BookDto(
    int Id,
    string Isbn,
    string Title,
    string Author,
    string Publisher,
    int PublicationYear,
    string? Description,
    int CategoryId,
    string CategoryName,
    int ShelfId,
    string ShelfCode,
    string ShelfLocation,
    int TotalCopies,
    int AvailableCopies,
    AvailabilityStatus AvailabilityStatus,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed record CurrentBorrowerDto(int LoanId, int UserId, string FullName, string Username, DateTime BorrowedAt,
    DateTime DueDate, bool IsOverdue);

/// <summary>Book details. <see cref="CurrentBorrowers"/> is only filled in for librarians.</summary>
public sealed record BookDetailDto(BookDto Book, bool BorrowedByCurrentUser, int? CurrentUserLoanId,
    IReadOnlyList<CurrentBorrowerDto>? CurrentBorrowers);

public sealed record CreateBookRequest(
    string Isbn,
    string Title,
    string Author,
    string Publisher,
    int PublicationYear,
    int CategoryId,
    int ShelfId,
    int TotalCopies,
    string? Description);

public sealed record UpdateBookRequest(
    string Isbn,
    string Title,
    string Author,
    string Publisher,
    int PublicationYear,
    int CategoryId,
    int ShelfId,
    int TotalCopies,
    string? Description);

public enum BookSortField
{
    Title,
    Author,
    PublicationYear,
    CreatedAt,
    Availability,
}

public sealed record BookSearchQuery : PageQuery
{
    /// <summary>Free text matched against title, author and ISBN.</summary>
    public string? Search { get; init; }
    public string? Title { get; init; }
    public string? Author { get; init; }
    public string? Isbn { get; init; }
    public string? Publisher { get; init; }
    public int? CategoryId { get; init; }
    public int? ShelfId { get; init; }
    public AvailabilityStatus? Status { get; init; }
    public int? YearFrom { get; init; }
    public int? YearTo { get; init; }
    public BookSortField SortBy { get; init; } = BookSortField.Title;
    public SortDirection SortDirection { get; init; } = SortDirection.Asc;
}

public static class BookMappings
{
    public static BookDto ToDto(this Book b) => new(
        b.Id, b.Isbn, b.Title, b.Author, b.Publisher, b.PublicationYear, b.Description,
        b.CategoryId, b.Category?.Name ?? string.Empty,
        b.ShelfId, b.Shelf?.Code ?? string.Empty, b.Shelf?.Location ?? string.Empty,
        b.TotalCopies, b.AvailableCopies, b.AvailabilityStatus, b.CreatedAt, b.UpdatedAt);
}
