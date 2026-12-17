using FluentValidation;
using Lms.Application.Abstractions.Persistence;
using Lms.Application.Abstractions.Security;
using Lms.Application.Common.Exceptions;
using Lms.Application.Common.Models;
using Lms.Application.Common.Validation;
using Lms.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Lms.Application.Features.Books;

public interface IBookService
{
    Task<PagedResult<BookDto>> SearchAsync(BookSearchQuery query, CancellationToken ct = default);
    Task<BookDetailDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<BookDto> CreateAsync(CreateBookRequest request, CancellationToken ct = default);
    Task<BookDto> UpdateAsync(int id, UpdateBookRequest request, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

internal sealed class BookService(
    IBookRepository books,
    ICategoryRepository categories,
    IShelfRepository shelves,
    ILoanRepository loans,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider clock,
    IValidator<BookSearchQuery> searchValidator,
    IValidator<CreateBookRequest> createValidator,
    IValidator<UpdateBookRequest> updateValidator,
    ILogger<BookService> logger) : IBookService
{
    public async Task<PagedResult<BookDto>> SearchAsync(BookSearchQuery query, CancellationToken ct = default)
    {
        await searchValidator.EnsureValidAsync(query, ct);
        var page = await books.SearchAsync(query, ct);
        return page.Map(b => b.ToDto());
    }

    public async Task<BookDetailDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var book = await books.GetByIdAsync(id, ct) ?? throw new NotFoundException("Book", id);
        var activeLoans = await loans.GetActiveByBookAsync(id, ct);
        var now = clock.GetUtcNow().UtcDateTime;

        var mine = currentUser.UserId is { } uid ? activeLoans.FirstOrDefault(l => l.UserId == uid) : null;
        var borrowers = currentUser.IsLibrarian
            ? activeLoans.Select(l => new CurrentBorrowerDto(l.Id, l.UserId, l.User!.FullName, l.User.Username,
                l.BorrowedAt, l.DueDate, l.IsOverdue(now))).ToList()
            : null;

        return new BookDetailDto(book.ToDto(), mine is not null, mine?.Id, borrowers);
    }

    public async Task<BookDto> CreateAsync(CreateBookRequest request, CancellationToken ct = default)
    {
        await createValidator.EnsureValidAsync(request, ct);
        await EnsureReferencesAsync(request.Isbn, request.CategoryId, request.ShelfId, null, ct);

        var book = new Book(request.Isbn, request.Title, request.Author, request.Publisher, request.PublicationYear,
            request.CategoryId, request.ShelfId, request.TotalCopies, request.Description);
        books.Add(book);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Book {BookId} '{Title}' added by {User}", book.Id, book.Title, currentUser.Username);
        return (await books.GetByIdAsync(book.Id, ct))!.ToDto();
    }

    public async Task<BookDto> UpdateAsync(int id, UpdateBookRequest request, CancellationToken ct = default)
    {
        await updateValidator.EnsureValidAsync(request, ct);
        var book = await books.GetByIdAsync(id, ct) ?? throw new NotFoundException("Book", id);
        await EnsureReferencesAsync(request.Isbn, request.CategoryId, request.ShelfId, id, ct);

        book.UpdateDetails(request.Isbn, request.Title, request.Author, request.Publisher, request.PublicationYear,
            request.CategoryId, request.ShelfId, request.Description);
        book.SetTotalCopies(request.TotalCopies);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Book {BookId} updated by {User}", id, currentUser.Username);
        return (await books.GetByIdAsync(id, ct))!.ToDto();
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var book = await books.GetByIdAsync(id, ct) ?? throw new NotFoundException("Book", id);
        book.Remove();
        await unitOfWork.SaveChangesAsync(ct);
        logger.LogInformation("Book {BookId} removed from inventory by {User}", id, currentUser.Username);
    }

    private async Task EnsureReferencesAsync(string isbn, int categoryId, int shelfId, int? bookId, CancellationToken ct)
    {
        var errors = new List<FluentValidation.Results.ValidationFailure>();
        if (!await categories.ExistsAsync(categoryId, ct))
            errors.Add(new("CategoryId", $"Category {categoryId} does not exist."));
        if (!await shelves.ExistsAsync(shelfId, ct))
            errors.Add(new("ShelfId", $"Shelf {shelfId} does not exist."));
        if (errors.Count > 0) throw new ValidationException(errors);

        if (await books.IsbnExistsAsync(Book.NormalizeIsbn(isbn), bookId, ct))
            throw new ConflictException($"A book with ISBN {isbn} already exists.");
    }
}
