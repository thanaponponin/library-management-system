using FluentValidation;
using Lms.Application.Abstractions.Persistence;
using Lms.Application.Common.Exceptions;
using Lms.Application.Common.Validation;
using Lms.Domain.Entities;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace Lms.Application.Features.Catalog;

public sealed record CategoryDto(int Id, string Name, string? Description);
public sealed record ShelfDto(int Id, string Code, string Location, string? Description);
public sealed record CreateCategoryRequest(string Name, string? Description);
public sealed record CreateShelfRequest(string Code, string Location, string? Description);

public sealed class CreateCategoryRequestValidator : AbstractValidator<CreateCategoryRequest>
{
    public CreateCategoryRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}

public sealed class CreateShelfRequestValidator : AbstractValidator<CreateShelfRequest>
{
    public CreateShelfRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(20).Matches("^[A-Za-z0-9-]+$")
            .WithMessage("Shelf code may contain letters, digits and '-' only.");
        RuleFor(x => x.Location).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}

/// <summary>Reference data (categories and shelves). Read-heavy and rarely changed, so it is cached in memory.</summary>
public interface ICatalogService
{
    Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken ct = default);
    Task<CategoryDto> CreateCategoryAsync(CreateCategoryRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<ShelfDto>> GetShelvesAsync(CancellationToken ct = default);
    Task<ShelfDto> CreateShelfAsync(CreateShelfRequest request, CancellationToken ct = default);
}

internal sealed class CatalogService(
    ICategoryRepository categories,
    IShelfRepository shelves,
    IUnitOfWork unitOfWork,
    IMemoryCache cache,
    IValidator<CreateCategoryRequest> categoryValidator,
    IValidator<CreateShelfRequest> shelfValidator,
    ILogger<CatalogService> logger) : ICatalogService
{
    internal const string CategoriesKey = "catalog:categories";
    internal const string ShelvesKey = "catalog:shelves";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(30);

    public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken ct = default) =>
        (await cache.GetOrCreateAsync(CategoriesKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            logger.LogDebug("Category cache miss; loading from database");
            var all = await categories.GetAllAsync(ct);
            return (IReadOnlyList<CategoryDto>)all.Select(c => new CategoryDto(c.Id, c.Name, c.Description)).ToList();
        }))!;

    public async Task<IReadOnlyList<ShelfDto>> GetShelvesAsync(CancellationToken ct = default) =>
        (await cache.GetOrCreateAsync(ShelvesKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            logger.LogDebug("Shelf cache miss; loading from database");
            var all = await shelves.GetAllAsync(ct);
            return (IReadOnlyList<ShelfDto>)all.Select(s => new ShelfDto(s.Id, s.Code, s.Location, s.Description)).ToList();
        }))!;

    public async Task<CategoryDto> CreateCategoryAsync(CreateCategoryRequest request, CancellationToken ct = default)
    {
        await categoryValidator.EnsureValidAsync(request, ct);
        if (await categories.NameExistsAsync(request.Name.Trim(), ct))
            throw new ConflictException($"Category '{request.Name}' already exists.");

        var category = new Category(request.Name, request.Description);
        categories.Add(category);
        await unitOfWork.SaveChangesAsync(ct);
        cache.Remove(CategoriesKey);
        return new CategoryDto(category.Id, category.Name, category.Description);
    }

    public async Task<ShelfDto> CreateShelfAsync(CreateShelfRequest request, CancellationToken ct = default)
    {
        await shelfValidator.EnsureValidAsync(request, ct);
        if (await shelves.CodeExistsAsync(request.Code.Trim().ToUpperInvariant(), ct))
            throw new ConflictException($"Shelf '{request.Code}' already exists.");

        var shelf = new Shelf(request.Code, request.Location, request.Description);
        shelves.Add(shelf);
        await unitOfWork.SaveChangesAsync(ct);
        cache.Remove(ShelvesKey);
        return new ShelfDto(shelf.Id, shelf.Code, shelf.Location, shelf.Description);
    }
}
