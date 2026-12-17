using Lms.Api.Infrastructure;
using Lms.Application.Common.Models;
using Lms.Application.Features.Loans;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Api.Controllers;

public sealed class LoansController(ILoanService loans) : ApiControllerBase
{
    /// <summary>Borrow a book for yourself.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(LoanDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LoanDto>> Borrow(BorrowRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await loans.BorrowAsync(request, ct));

    /// <summary>Librarian: assign a book to a user.</summary>
    [HttpPost("assign")]
    [Authorize(Policy = Policies.Librarian)]
    [ProducesResponseType(typeof(LoanDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LoanDto>> Assign(AssignLoanRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await loans.AssignAsync(request, ct));

    /// <summary>Return a borrowed book. Members can return their own loans; librarians any loan.</summary>
    [HttpPost("{id:int}/return")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public Task<LoanDto> Return(int id, CancellationToken ct) => loans.ReturnAsync(id, ct);

    /// <summary>Your own borrowing history.</summary>
    [HttpGet("me")]
    public Task<PagedResult<LoanDto>> Mine([FromQuery] LoanSearchQuery query, CancellationToken ct) =>
        loans.GetMyLoansAsync(query, ct);

    /// <summary>Librarian: the full borrowing and return transaction history.</summary>
    [HttpGet]
    [Authorize(Policy = Policies.Librarian)]
    public Task<PagedResult<LoanDto>> Search([FromQuery] LoanSearchQuery query, CancellationToken ct) =>
        loans.SearchAsync(query, ct);
}
