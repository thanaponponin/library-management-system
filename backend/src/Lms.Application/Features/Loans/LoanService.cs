using FluentValidation;
using Lms.Application.Abstractions.Persistence;
using Lms.Application.Abstractions.Security;
using Lms.Application.Common.Exceptions;
using Lms.Application.Common.Models;
using Lms.Application.Common.Validation;
using Lms.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Lms.Application.Features.Loans;

public interface ILoanService
{
    /// <summary>The signed-in user borrows a book for themself.</summary>
    Task<LoanDto> BorrowAsync(BorrowRequest request, CancellationToken ct = default);

    /// <summary>A librarian assigns a book to a user (e.g. at the front desk).</summary>
    Task<LoanDto> AssignAsync(AssignLoanRequest request, CancellationToken ct = default);

    /// <summary>Members may return their own loans; librarians may process any return.</summary>
    Task<LoanDto> ReturnAsync(int loanId, CancellationToken ct = default);

    Task<PagedResult<LoanDto>> GetMyLoansAsync(LoanSearchQuery query, CancellationToken ct = default);
    Task<PagedResult<LoanDto>> SearchAsync(LoanSearchQuery query, CancellationToken ct = default);
}

internal sealed class LoanService(
    ILoanRepository loans,
    IBookRepository books,
    IUserRepository users,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider clock,
    IValidator<BorrowRequest> borrowValidator,
    IValidator<AssignLoanRequest> assignValidator,
    IValidator<LoanSearchQuery> searchValidator,
    ILogger<LoanService> logger) : ILoanService
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<LoanDto> BorrowAsync(BorrowRequest request, CancellationToken ct = default)
    {
        await borrowValidator.EnsureValidAsync(request, ct);
        var me = await GetUserAsync(currentUser.RequireUserId(), ct);
        return await CreateLoanAsync(request.BookId, borrower: me, issuedBy: me, Loan.DefaultLoanDays, ct);
    }

    public async Task<LoanDto> AssignAsync(AssignLoanRequest request, CancellationToken ct = default)
    {
        if (!currentUser.IsLibrarian) throw new ForbiddenException("Only librarians can assign books to users.");
        await assignValidator.EnsureValidAsync(request, ct);

        var librarian = await GetUserAsync(currentUser.RequireUserId(), ct);
        var borrower = await GetUserAsync(request.UserId, ct);
        return await CreateLoanAsync(request.BookId, borrower, librarian, request.LoanDays ?? Loan.DefaultLoanDays, ct);
    }

    public async Task<LoanDto> ReturnAsync(int loanId, CancellationToken ct = default)
    {
        var processedBy = await GetUserAsync(currentUser.RequireUserId(), ct);
        var loan = await loans.GetByIdAsync(loanId, ct) ?? throw new NotFoundException("Loan", loanId);

        if (!currentUser.IsLibrarian && loan.UserId != processedBy.Id)
            throw new ForbiddenException("You can only return books that you borrowed.");

        loan.Return(processedBy, Now);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Loan {LoanId}: book {BookId} returned by user {UserId}, processed by {ProcessedBy}",
            loan.Id, loan.BookId, loan.UserId, processedBy.Username);
        return loan.ToDto(Now);
    }

    public async Task<PagedResult<LoanDto>> GetMyLoansAsync(LoanSearchQuery query, CancellationToken ct = default)
    {
        var userId = currentUser.RequireUserId();
        return await SearchInternalAsync(query with { UserId = userId }, ct);
    }

    public async Task<PagedResult<LoanDto>> SearchAsync(LoanSearchQuery query, CancellationToken ct = default)
    {
        if (!currentUser.IsLibrarian) throw new ForbiddenException("Only librarians can view all transactions.");
        return await SearchInternalAsync(query, ct);
    }

    private async Task<PagedResult<LoanDto>> SearchInternalAsync(LoanSearchQuery query, CancellationToken ct)
    {
        await searchValidator.EnsureValidAsync(query, ct);
        var now = Now;
        var page = await loans.SearchAsync(query, now, ct);
        return page.Map(l => l.ToDto(now));
    }

    private async Task<LoanDto> CreateLoanAsync(int bookId, User borrower, User issuedBy, int loanDays, CancellationToken ct)
    {
        var book = await books.GetByIdAsync(bookId, ct) ?? throw new NotFoundException("Book", bookId);
        var activeLoans = await loans.CountActiveByUserAsync(borrower.Id, ct);
        var alreadyHasBook = await loans.HasActiveLoanAsync(borrower.Id, bookId, ct);

        // Business rules (availability, limits, duplicates) live in the domain model.
        var loan = Loan.Create(book, borrower, issuedBy, Now, activeLoans, alreadyHasBook, loanDays);
        loans.Add(loan);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Loan {LoanId}: book {BookId} '{Title}' issued to {Borrower} by {IssuedBy}, due {DueDate:yyyy-MM-dd}",
            loan.Id, book.Id, book.Title, borrower.Username, issuedBy.Username, loan.DueDate);

        return (await loans.GetByIdAsync(loan.Id, ct))!.ToDto(Now);
    }

    private async Task<User> GetUserAsync(int id, CancellationToken ct) =>
        await users.GetByIdAsync(id, ct) ?? throw new NotFoundException("User", id);
}
