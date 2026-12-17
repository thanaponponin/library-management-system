using Lms.Api.Infrastructure;
using Lms.Application.Common.Models;
using Lms.Application.Features.Books;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Api.Controllers;

public sealed class BooksController(IBookService books) : ApiControllerBase
{
    /// <summary>Searches the inventory with filtering, sorting and pagination.</summary>
    [HttpGet]
    public Task<PagedResult<BookDto>> Search([FromQuery] BookSearchQuery query, CancellationToken ct) =>
        books.SearchAsync(query, ct);

    /// <summary>Book details. Librarians also see who currently has a copy.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public Task<BookDetailDto> Get(int id, CancellationToken ct) => books.GetByIdAsync(id, ct);

    [HttpPost]
    [Authorize(Policy = Policies.Librarian)]
    [ProducesResponseType(typeof(BookDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BookDto>> Create(CreateBookRequest request, CancellationToken ct)
    {
        var book = await books.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = book.Id, version = "1" }, book);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.Librarian)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public Task<BookDto> Update(int id, UpdateBookRequest request, CancellationToken ct) =>
        books.UpdateAsync(id, request, ct);

    /// <summary>Removes a book from the inventory. Its borrowing history is kept.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.Librarian)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await books.DeleteAsync(id, ct);
        return NoContent();
    }
}
