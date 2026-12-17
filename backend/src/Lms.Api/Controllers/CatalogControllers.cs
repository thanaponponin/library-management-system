using Lms.Api.Infrastructure;
using Lms.Application.Features.Catalog;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Api.Controllers;

public sealed class CategoriesController(ICatalogService catalog) : ApiControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<CategoryDto>> GetAll(CancellationToken ct) => catalog.GetCategoriesAsync(ct);

    [HttpPost]
    [Authorize(Policy = Policies.Librarian)]
    [ProducesResponseType(typeof(CategoryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CategoryDto>> Create(CreateCategoryRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await catalog.CreateCategoryAsync(request, ct));
}

public sealed class ShelvesController(ICatalogService catalog) : ApiControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<ShelfDto>> GetAll(CancellationToken ct) => catalog.GetShelvesAsync(ct);

    [HttpPost]
    [Authorize(Policy = Policies.Librarian)]
    [ProducesResponseType(typeof(ShelfDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ShelfDto>> Create(CreateShelfRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await catalog.CreateShelfAsync(request, ct));
}
