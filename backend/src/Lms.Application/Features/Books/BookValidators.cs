using FluentValidation;
using Lms.Application.Common.Validation;

namespace Lms.Application.Features.Books;

internal static class BookRules
{
    public const int MinYear = 1450; // printing press

    public static void Apply<T>(AbstractValidator<T> v,
        Func<T, string> isbn, Func<T, string> title, Func<T, string> author, Func<T, string> publisher,
        Func<T, int> year, Func<T, int> category, Func<T, int> shelf, Func<T, int> copies, Func<T, string?> description)
    {
        v.RuleFor(x => isbn(x)).NotEmpty().ValidIsbn().OverridePropertyName("Isbn");
        v.RuleFor(x => title(x)).NotEmpty().MaximumLength(300).OverridePropertyName("Title");
        v.RuleFor(x => author(x)).NotEmpty().MaximumLength(200).OverridePropertyName("Author");
        v.RuleFor(x => publisher(x)).NotEmpty().MaximumLength(200).OverridePropertyName("Publisher");
        v.RuleFor(x => year(x)).InclusiveBetween(MinYear, DateTime.UtcNow.Year + 1)
            .OverridePropertyName("PublicationYear");
        v.RuleFor(x => category(x)).GreaterThan(0).WithMessage("Category is required.").OverridePropertyName("CategoryId");
        v.RuleFor(x => shelf(x)).GreaterThan(0).WithMessage("Shelf is required.").OverridePropertyName("ShelfId");
        v.RuleFor(x => copies(x)).InclusiveBetween(1, 1000).OverridePropertyName("TotalCopies");
        v.RuleFor(x => description(x)).MaximumLength(2000).OverridePropertyName("Description");
    }
}

public sealed class CreateBookRequestValidator : AbstractValidator<CreateBookRequest>
{
    public CreateBookRequestValidator() => BookRules.Apply(this, x => x.Isbn, x => x.Title, x => x.Author,
        x => x.Publisher, x => x.PublicationYear, x => x.CategoryId, x => x.ShelfId, x => x.TotalCopies, x => x.Description);
}

public sealed class UpdateBookRequestValidator : AbstractValidator<UpdateBookRequest>
{
    public UpdateBookRequestValidator() => BookRules.Apply(this, x => x.Isbn, x => x.Title, x => x.Author,
        x => x.Publisher, x => x.PublicationYear, x => x.CategoryId, x => x.ShelfId, x => x.TotalCopies, x => x.Description);
}

public sealed class BookSearchQueryValidator : AbstractValidator<BookSearchQuery>
{
    public BookSearchQueryValidator()
    {
        this.ApplyPagingRules();
        RuleFor(x => x.Search).MaximumLength(200);
        RuleFor(x => x.Title).MaximumLength(300);
        RuleFor(x => x.Author).MaximumLength(200);
        RuleFor(x => x.Isbn).MaximumLength(20);
        RuleFor(x => x.Publisher).MaximumLength(200);
        RuleFor(x => x.YearTo).GreaterThanOrEqualTo(x => x.YearFrom)
            .When(x => x.YearFrom.HasValue && x.YearTo.HasValue)
            .WithMessage("'Year To' must be greater than or equal to 'Year From'.");
        RuleFor(x => x.SortBy).IsInEnum();
        RuleFor(x => x.SortDirection).IsInEnum();
        RuleFor(x => x.Status).IsInEnum();
    }
}
