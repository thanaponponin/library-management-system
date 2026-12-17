using FluentValidation;
using Lms.Application.Common.Models;

namespace Lms.Application.Common.Validation;

public static class ValidationExtensions
{
    /// <summary>Validates and throws <see cref="ValidationException"/> (mapped to HTTP 400) when invalid.</summary>
    public static async Task EnsureValidAsync<T>(this IValidator<T> validator, T instance, CancellationToken ct)
    {
        var result = await validator.ValidateAsync(instance, ct);
        if (!result.IsValid) throw new ValidationException(result.Errors);
    }

    public static void ApplyPagingRules<T>(this AbstractValidator<T> validator) where T : PageQuery
    {
        validator.RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        validator.RuleFor(x => x.PageSize).InclusiveBetween(1, PageQuery.MaxPageSize);
    }

    public static IRuleBuilderOptions<T, string> ValidIsbn<T>(this IRuleBuilder<T, string> rule) =>
        rule.Must(IsbnValidator.IsValid).WithMessage("'{PropertyName}' must be a valid ISBN-10 or ISBN-13.");
}

public static class IsbnValidator
{
    public static bool IsValid(string? isbn)
    {
        if (string.IsNullOrWhiteSpace(isbn)) return false;
        var digits = Domain.Entities.Book.NormalizeIsbn(isbn);
        return digits.Length switch
        {
            10 => IsValidIsbn10(digits),
            13 => IsValidIsbn13(digits),
            _ => false,
        };
    }

    private static bool IsValidIsbn10(string s)
    {
        var sum = 0;
        for (var i = 0; i < 10; i++)
        {
            int value;
            if (s[i] == 'X') { if (i != 9) return false; value = 10; }
            else value = s[i] - '0';
            sum += value * (10 - i);
        }
        return sum % 11 == 0;
    }

    private static bool IsValidIsbn13(string s)
    {
        if (s.Contains('X')) return false;
        var sum = 0;
        for (var i = 0; i < 12; i++) sum += (s[i] - '0') * (i % 2 == 0 ? 1 : 3);
        var check = (10 - sum % 10) % 10;
        return check == s[12] - '0';
    }
}
