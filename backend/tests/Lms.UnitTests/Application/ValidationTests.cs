using Lms.Application.Common.Validation;
using Lms.Application.Features.Auth;
using Lms.Application.Features.Books;
using Lms.Infrastructure.Persistence.Seed;

namespace Lms.UnitTests.Application;

public class ValidationTests
{
    [Theory]
    [InlineData("9780132350884", true)]
    [InlineData("978-0-13-235088-4", true)]
    [InlineData("0306406152", true)]
    [InlineData("9780132350885", false)] // wrong check digit
    [InlineData("12345", false)]
    [InlineData("", false)]
    public void Isbn_checksum_is_verified(string isbn, bool expected) =>
        Assert.Equal(expected, IsbnValidator.IsValid(isbn));

    [Fact]
    public void All_seed_books_have_valid_isbns() =>
        Assert.All(SeedData.Books, b => Assert.True(IsbnValidator.IsValid(b.Isbn), $"{b.Title}: {b.Isbn}"));

    [Fact]
    public void Weak_passwords_are_rejected_on_registration()
    {
        var result = new RegisterRequestValidator().Validate(
            new RegisterRequest("new.user", "user@test.local", "New User", "password"));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Password");
    }

    [Fact]
    public void A_complete_book_request_is_valid()
    {
        var result = new CreateBookRequestValidator().Validate(new CreateBookRequest(
            "9780132350884", "Clean Code", "Robert C. Martin", "Prentice Hall", 2008, 1, 1, 2, null));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Book_search_rejects_an_inverted_year_range()
    {
        var result = new BookSearchQueryValidator().Validate(new BookSearchQuery { YearFrom = 2020, YearTo = 2000 });

        Assert.False(result.IsValid);
    }
}
