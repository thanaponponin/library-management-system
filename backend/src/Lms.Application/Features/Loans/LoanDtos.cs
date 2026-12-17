using Lms.Application.Common.Models;
using Lms.Domain.Entities;
using Lms.Domain.Enums;

namespace Lms.Application.Features.Loans;

/// <summary>Status shown to clients: persisted <see cref="LoanStatus"/> plus the derived "Overdue" state.</summary>
public enum LoanState
{
    Borrowed,
    Overdue,
    Returned,
}

public sealed record LoanDto(
    int Id,
    int BookId,
    string BookTitle,
    string BookAuthor,
    string BookIsbn,
    int UserId,
    string UserFullName,
    string Username,
    string UserEmail,
    string IssuedBy,
    DateTime BorrowedAt,
    DateTime DueDate,
    DateTime? ReturnedAt,
    string? ReturnProcessedBy,
    LoanState Status);

public sealed record BorrowRequest(int BookId);

public sealed record AssignLoanRequest(int BookId, int UserId, int? LoanDays);

public sealed record LoanSearchQuery : PageQuery
{
    public int? UserId { get; init; }
    public int? BookId { get; init; }
    public LoanState? Status { get; init; }
    /// <summary>Free text matched against book title, ISBN, borrower name and username.</summary>
    public string? Search { get; init; }
    public DateTime? BorrowedFrom { get; init; }
    public DateTime? BorrowedTo { get; init; }
    public SortDirection SortDirection { get; init; } = SortDirection.Desc;
}

public static class LoanMappings
{
    public static LoanDto ToDto(this Loan l, DateTime now) => new(
        l.Id, l.BookId, l.Book?.Title ?? string.Empty, l.Book?.Author ?? string.Empty, l.Book?.Isbn ?? string.Empty,
        l.UserId, l.User?.FullName ?? string.Empty, l.User?.Username ?? string.Empty, l.User?.Email ?? string.Empty,
        l.IssuedBy?.FullName ?? string.Empty, l.BorrowedAt, l.DueDate, l.ReturnedAt, l.ReturnProcessedBy?.FullName,
        l.Status == LoanStatus.Returned ? LoanState.Returned
            : l.IsOverdue(now) ? LoanState.Overdue : LoanState.Borrowed);
}
