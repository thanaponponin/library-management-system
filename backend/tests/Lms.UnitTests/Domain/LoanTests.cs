using Lms.Domain.Entities;
using Lms.Domain.Enums;
using Lms.Domain.Exceptions;
using Lms.UnitTests.TestSupport;

namespace Lms.UnitTests.Domain;

public class LoanTests
{
    private readonly User _member = TestData.Member();
    private readonly User _librarian = TestData.Librarian();

    [Fact]
    public void Creating_a_loan_records_dates_and_takes_a_copy()
    {
        var book = TestData.Book(copies: 2);

        var loan = Loan.Create(book, _member, _librarian, TestData.Now, activeLoansOfBorrower: 0,
            borrowerAlreadyHasThisBook: false);

        Assert.Equal(LoanStatus.Borrowed, loan.Status);
        Assert.Equal(TestData.Now, loan.BorrowedAt);
        Assert.Equal(TestData.Now.AddDays(Loan.DefaultLoanDays), loan.DueDate);
        Assert.Equal(_member.Id, loan.UserId);
        Assert.Equal(_librarian.Id, loan.IssuedById);
        Assert.Equal(1, book.AvailableCopies);
    }

    [Fact]
    public void Borrowing_is_blocked_at_the_loan_limit()
    {
        var book = TestData.Book();

        var ex = Assert.Throws<DomainException>(() =>
            Loan.Create(book, _member, _member, TestData.Now, Loan.MaxActiveLoansPerUser, false));

        Assert.Equal("loan_limit", ex.Code);
        Assert.Equal(1, book.AvailableCopies); // nothing taken out
    }

    [Fact]
    public void Borrowing_a_second_copy_of_the_same_book_is_blocked()
    {
        var ex = Assert.Throws<DomainException>(() =>
            Loan.Create(TestData.Book(copies: 3), _member, _member, TestData.Now, 1, borrowerAlreadyHasThisBook: true));

        Assert.Equal("already_borrowed", ex.Code);
    }

    [Fact]
    public void Inactive_users_cannot_borrow()
    {
        _member.Deactivate();

        var ex = Assert.Throws<DomainException>(() =>
            Loan.Create(TestData.Book(), _member, _librarian, TestData.Now, 0, false));
        Assert.Equal("user_inactive", ex.Code);
    }

    [Fact]
    public void Returning_records_the_date_and_restores_availability()
    {
        var book = TestData.Book(copies: 1);
        var loan = Loan.Create(book, _member, _member, TestData.Now, 0, false);
        var returnedAt = TestData.Now.AddDays(3);

        loan.Return(_librarian, returnedAt);

        Assert.Equal(LoanStatus.Returned, loan.Status);
        Assert.Equal(returnedAt, loan.ReturnedAt);
        Assert.Equal(_librarian.Id, loan.ReturnProcessedById);
        Assert.Equal(AvailabilityStatus.Available, book.AvailabilityStatus);
    }

    [Fact]
    public void A_loan_cannot_be_returned_twice()
    {
        var loan = Loan.Create(TestData.Book(), _member, _member, TestData.Now, 0, false);
        loan.Return(_member, TestData.Now.AddDays(1));

        var ex = Assert.Throws<DomainException>(() => loan.Return(_member, TestData.Now.AddDays(2)));
        Assert.Equal("already_returned", ex.Code);
    }

    [Fact]
    public void A_loan_is_overdue_only_after_the_due_date_while_not_returned()
    {
        var loan = Loan.Create(TestData.Book(), _member, _member, TestData.Now, 0, false);

        Assert.False(loan.IsOverdue(loan.DueDate));
        Assert.True(loan.IsOverdue(loan.DueDate.AddMinutes(1)));

        loan.Return(_member, loan.DueDate.AddDays(1));
        Assert.False(loan.IsOverdue(loan.DueDate.AddDays(2)));
    }
}
