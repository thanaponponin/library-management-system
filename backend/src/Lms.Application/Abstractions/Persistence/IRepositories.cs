using Lms.Application.Common.Models;
using Lms.Application.Features.Books;
using Lms.Application.Features.Loans;
using Lms.Application.Features.Users;
using Lms.Domain.Entities;

namespace Lms.Application.Abstractions.Persistence;

/// <summary>Commits all changes made through the repositories as one transaction.</summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

public interface IBookRepository
{
    Task<Book?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<bool> IsbnExistsAsync(string isbn, int? excludeBookId = null, CancellationToken ct = default);
    Task<PagedResult<Book>> SearchAsync(BookSearchQuery query, CancellationToken ct = default);
    Task<IReadOnlyList<Book>> GetRecommendationCandidatesAsync(IReadOnlyCollection<int> excludeBookIds,
        IReadOnlyCollection<int> categoryIds, IReadOnlyCollection<string> authors, int take, CancellationToken ct = default);
    Task<IReadOnlyList<Book>> GetMostBorrowedAvailableAsync(IReadOnlyCollection<int> excludeBookIds, int take,
        CancellationToken ct = default);
    Task<IReadOnlyDictionary<int, int>> GetBorrowCountsAsync(IReadOnlyCollection<int> bookIds, CancellationToken ct = default);
    void Add(Book book);
}

public interface ICategoryRepository
{
    Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken ct = default);
    Task<bool> ExistsAsync(int id, CancellationToken ct = default);
    Task<bool> NameExistsAsync(string name, CancellationToken ct = default);
    void Add(Category category);
}

public interface IShelfRepository
{
    Task<IReadOnlyList<Shelf>> GetAllAsync(CancellationToken ct = default);
    Task<bool> ExistsAsync(int id, CancellationToken ct = default);
    Task<bool> CodeExistsAsync(string code, CancellationToken ct = default);
    void Add(Shelf shelf);
}

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<User?> GetByUsernameOrEmailAsync(string usernameOrEmail, CancellationToken ct = default);
    Task<bool> UsernameExistsAsync(string username, CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string email, CancellationToken ct = default);
    Task<PagedResult<UserWithStats>> SearchAsync(UserSearchQuery query, CancellationToken ct = default);
    void Add(User user);
}

public sealed record UserWithStats(User User, int ActiveLoans);

public interface ILoanRepository
{
    Task<Loan?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<int> CountActiveByUserAsync(int userId, CancellationToken ct = default);
    Task<bool> HasActiveLoanAsync(int userId, int bookId, CancellationToken ct = default);
    Task<IReadOnlyList<Loan>> GetActiveByBookAsync(int bookId, CancellationToken ct = default);
    Task<PagedResult<Loan>> SearchAsync(LoanSearchQuery query, DateTime now, CancellationToken ct = default);
    Task<IReadOnlyList<Book>> GetBooksBorrowedByUserAsync(int userId, CancellationToken ct = default);
    void Add(Loan loan);
}

public interface IAuditLogRepository
{
    Task<PagedResult<AuditLog>> SearchAsync(Features.Audit.AuditLogQuery query, CancellationToken ct = default);
}
