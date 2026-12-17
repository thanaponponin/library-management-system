using Lms.Domain.Enums;
using Lms.Domain.Exceptions;
using Lms.UnitTests.TestSupport;

namespace Lms.UnitTests.Domain;

public class BookTests
{
    [Fact]
    public void New_book_is_available_with_all_copies()
    {
        var book = TestData.Book(copies: 3);

        Assert.Equal(3, book.AvailableCopies);
        Assert.Equal(AvailabilityStatus.Available, book.AvailabilityStatus);
    }

    [Fact]
    public void Checking_out_the_last_copy_makes_the_book_unavailable()
    {
        var book = TestData.Book(copies: 1);

        book.CheckOut();

        Assert.Equal(0, book.AvailableCopies);
        Assert.Equal(AvailabilityStatus.Unavailable, book.AvailabilityStatus);
    }

    [Fact]
    public void Checking_out_an_unavailable_book_is_rejected()
    {
        var book = TestData.Book(copies: 1);
        book.CheckOut();

        var ex = Assert.Throws<DomainException>(book.CheckOut);
        Assert.Equal("book_unavailable", ex.Code);
    }

    [Fact]
    public void Checking_in_more_copies_than_owned_is_rejected()
    {
        var book = TestData.Book(copies: 2);

        Assert.Throws<DomainException>(book.CheckIn);
    }

    [Fact]
    public void Total_copies_cannot_drop_below_copies_on_loan()
    {
        var book = TestData.Book(copies: 3);
        book.CheckOut();
        book.CheckOut();

        var ex = Assert.Throws<DomainException>(() => book.SetTotalCopies(1));
        Assert.Equal("copies_on_loan", ex.Code);
    }

    [Fact]
    public void Changing_total_copies_keeps_copies_on_loan()
    {
        var book = TestData.Book(copies: 3);
        book.CheckOut();

        book.SetTotalCopies(5);

        Assert.Equal(5, book.TotalCopies);
        Assert.Equal(4, book.AvailableCopies);
    }

    [Fact]
    public void A_book_with_copies_on_loan_cannot_be_removed()
    {
        var book = TestData.Book(copies: 2);
        book.CheckOut();

        Assert.Throws<DomainException>(book.Remove);
        Assert.False(book.IsDeleted);
    }

    [Fact]
    public void Concurrency_stamp_changes_on_every_stock_movement()
    {
        var book = TestData.Book(copies: 2);
        var before = book.ConcurrencyStamp;

        book.CheckOut();

        Assert.NotEqual(before, book.ConcurrencyStamp);
    }

    [Theory]
    [InlineData("978-0-13-235088-4", "9780132350884")]
    [InlineData("0 306 40615 x", "030640615X")]
    public void Isbn_is_normalized(string input, string expected) =>
        Assert.Equal(expected, Lms.Domain.Entities.Book.NormalizeIsbn(input));
}
