using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Lms.Application.Common.Models;
using Lms.Application.Features.Audit;
using Lms.Application.Features.Books;
using Lms.Application.Features.Loans;
using Lms.Domain.Enums;

namespace Lms.IntegrationTests;

public class BookAndLoanFlowTests(LmsApiFactory factory) : IClassFixture<LmsApiFactory>
{
    private static CreateBookRequest NewBook(int copies = 1, string? title = null) => new(
        ApiClient.NewIsbn(), title ?? "Integration " + Guid.NewGuid().ToString("N")[..8], "Test Author",
        "Test Publisher", 2020, CategoryId: 1, ShelfId: 1, TotalCopies: copies, Description: null);

    private static async Task<BookDto> CreateBookAsync(HttpClient librarian, CreateBookRequest request)
    {
        var response = await librarian.PostAsJsonAsync("/api/v1/books", request, ApiClient.Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.ReadAsync<BookDto>();
    }

    [Fact]
    public async Task Full_borrow_and_return_cycle_updates_availability_and_history()
    {
        var librarian = await factory.AsLibrarianAsync();
        var alice = await factory.AsNewMemberAsync();
        var bob = await factory.AsNewMemberAsync();
        var book = await CreateBookAsync(librarian, NewBook(copies: 1));

        // Alice borrows the only copy.
        var borrow = await alice.PostAsJsonAsync("/api/v1/loans", new BorrowRequest(book.Id), ApiClient.Json);
        Assert.Equal(HttpStatusCode.Created, borrow.StatusCode);
        var loan = await borrow.ReadAsync<LoanDto>();
        Assert.Equal(LoanState.Borrowed, loan.Status);

        var detail = await (await librarian.GetAsync($"/api/v1/books/{book.Id}")).ReadAsync<BookDetailDto>();
        Assert.Equal(AvailabilityStatus.Unavailable, detail.Book.AvailabilityStatus);
        Assert.Single(detail.CurrentBorrowers!); // librarian sees the current borrower

        // Bob cannot borrow it while it is out, and cannot return Alice's loan.
        var blocked = await bob.PostAsJsonAsync("/api/v1/loans", new BorrowRequest(book.Id), ApiClient.Json);
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        var problem = await blocked.ReadAsync<JsonElement>();
        Assert.Equal("book_unavailable", problem.GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await bob.PostAsync($"/api/v1/loans/{loan.Id}/return", null)).StatusCode);

        // Alice returns it; it becomes available and the history keeps the record.
        var returned = await (await alice.PostAsync($"/api/v1/loans/{loan.Id}/return", null)).ReadAsync<LoanDto>();
        Assert.Equal(LoanState.Returned, returned.Status);
        Assert.NotNull(returned.ReturnedAt);

        var after = await (await bob.GetAsync($"/api/v1/books/{book.Id}")).ReadAsync<BookDetailDto>();
        Assert.Equal(AvailabilityStatus.Available, after.Book.AvailabilityStatus);
        Assert.Null(after.CurrentBorrowers); // members never see other borrowers

        var history = await (await alice.GetAsync("/api/v1/loans/me")).ReadAsync<PagedResult<LoanDto>>();
        Assert.Contains(history.Items, l => l.Id == loan.Id && l.Status == LoanState.Returned);

        var all = await (await librarian.GetAsync($"/api/v1/loans?bookId={book.Id}")).ReadAsync<PagedResult<LoanDto>>();
        Assert.Single(all.Items);
    }

    [Fact]
    public async Task Librarian_can_assign_a_book_to_a_member()
    {
        var librarian = await factory.AsLibrarianAsync();
        var book = await CreateBookAsync(librarian, NewBook(copies: 2));

        var response = await librarian.PostAsJsonAsync("/api/v1/loans/assign",
            new AssignLoanRequest(book.Id, UserId: 2, LoanDays: 7), ApiClient.Json);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var loan = await response.ReadAsync<LoanDto>();
        Assert.Equal(2, loan.UserId);
        Assert.Equal("Lisa Librarian", loan.IssuedBy);
        Assert.Equal(7, (loan.DueDate - loan.BorrowedAt).TotalDays, precision: 3);
    }

    [Fact]
    public async Task Search_filters_sorts_and_paginates()
    {
        var librarian = await factory.AsLibrarianAsync();
        var tag = Guid.NewGuid().ToString("N")[..6];
        foreach (var n in new[] { "C", "A", "B" })
            await CreateBookAsync(librarian, NewBook(title: $"Search {tag} {n}"));

        var page = await (await librarian.GetAsync(
                $"/api/v1/books?title=Search%20{tag}&sortBy=Title&sortDirection=Desc&page=1&pageSize=2"))
            .ReadAsync<PagedResult<BookDto>>();

        Assert.Equal(3, page.TotalCount);
        Assert.Equal(2, page.TotalPages);
        Assert.Equal([$"Search {tag} C", $"Search {tag} B"], page.Items.Select(b => b.Title));

        var available = await (await librarian.GetAsync("/api/v1/books?status=Unavailable&pageSize=100"))
            .ReadAsync<PagedResult<BookDto>>();
        Assert.All(available.Items, b => Assert.Equal(0, b.AvailableCopies));
    }

    [Fact]
    public async Task Invalid_book_returns_field_errors()
    {
        var librarian = await factory.AsLibrarianAsync();

        var response = await librarian.PostAsJsonAsync("/api/v1/books",
            NewBook() with { Isbn = "123", Title = "" }, ApiClient.Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.ReadAsync<JsonElement>()).GetProperty("errors");
        Assert.True(errors.TryGetProperty("isbn", out _));
        Assert.True(errors.TryGetProperty("title", out _));
    }

    [Fact]
    public async Task Duplicate_isbn_returns_409()
    {
        var librarian = await factory.AsLibrarianAsync();
        var request = NewBook();
        await CreateBookAsync(librarian, request);

        var response = await librarian.PostAsJsonAsync("/api/v1/books", request, ApiClient.Json);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Removing_a_book_keeps_its_history_and_is_audited()
    {
        var librarian = await factory.AsLibrarianAsync();
        var member = await factory.AsNewMemberAsync();
        var book = await CreateBookAsync(librarian, NewBook());
        var loan = await (await member.PostAsJsonAsync("/api/v1/loans", new BorrowRequest(book.Id), ApiClient.Json))
            .ReadAsync<LoanDto>();

        // Cannot remove while on loan.
        Assert.Equal(HttpStatusCode.Conflict, (await librarian.DeleteAsync($"/api/v1/books/{book.Id}")).StatusCode);

        await member.PostAsync($"/api/v1/loans/{loan.Id}/return", null);
        Assert.Equal(HttpStatusCode.NoContent, (await librarian.DeleteAsync($"/api/v1/books/{book.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await librarian.GetAsync($"/api/v1/books/{book.Id}")).StatusCode);

        var history = await (await member.GetAsync("/api/v1/loans/me")).ReadAsync<PagedResult<LoanDto>>();
        Assert.Contains(history.Items, l => l.Id == loan.Id);

        var audit = await (await librarian.GetAsync($"/api/v1/audit-logs?entityType=Book&entityId={book.Id}"))
            .ReadAsync<PagedResult<AuditLogDto>>();
        Assert.Contains(audit.Items, a => a.Action == "Deleted" && a.Username == "librarian");
        Assert.Contains(audit.Items, a => a.Action == "Created");
    }
}
