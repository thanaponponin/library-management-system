using Lms.Application.Abstractions.Persistence;
using Lms.Application.Abstractions.Security;
using Lms.Application.Common.Exceptions;
using Lms.Application.Features.Loans;
using Lms.Domain.Entities;
using Lms.Domain.Enums;
using Lms.Domain.Exceptions;
using Lms.UnitTests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Lms.UnitTests.Application;

public class LoanServiceTests
{
    private readonly ILoanRepository _loans = Substitute.For<ILoanRepository>();
    private readonly IBookRepository _books = Substitute.For<IBookRepository>();
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();

    private readonly User _member = TestData.Member(10);
    private readonly User _otherMember = TestData.Member(11, "other");
    private readonly User _librarian = TestData.Librarian(1);

    private LoanService CreateSut() => new(_loans, _books, _users, _uow, _currentUser, new FixedClock(TestData.Now),
        new BorrowRequestValidator(), new AssignLoanRequestValidator(), new LoanSearchQueryValidator(),
        NullLogger<LoanService>.Instance);

    private void SignInAs(User user)
    {
        _currentUser.UserId.Returns(user.Id);
        _currentUser.Username.Returns(user.Username);
        _currentUser.Role.Returns(user.Role);
        _currentUser.IsLibrarian.Returns(user.Role == UserRole.Librarian);
        _currentUser.RequireUserId().Returns(user.Id);
        _users.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
    }

    [Fact]
    public async Task Borrowing_an_unavailable_book_fails_and_saves_nothing()
    {
        SignInAs(_member);
        var book = TestData.Book(copies: 1);
        book.CheckOut(); // someone else has the only copy
        _books.GetByIdAsync(book.Id, Arg.Any<CancellationToken>()).Returns(book);

        var ex = await Assert.ThrowsAsync<DomainException>(() => CreateSut().BorrowAsync(new BorrowRequest(book.Id)));

        Assert.Equal("book_unavailable", ex.Code);
        _loans.DidNotReceive().Add(Arg.Any<Loan>());
        await _uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Borrowing_an_available_book_creates_a_loan_for_the_caller()
    {
        SignInAs(_member);
        var book = TestData.Book(copies: 2);
        _books.GetByIdAsync(book.Id, Arg.Any<CancellationToken>()).Returns(book);
        Loan? added = null;
        _loans.When(l => l.Add(Arg.Any<Loan>())).Do(c => added = c.Arg<Loan>());
        _loans.GetByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(_ => added);

        var result = await CreateSut().BorrowAsync(new BorrowRequest(book.Id));

        Assert.Equal(_member.Id, result.UserId);
        Assert.Equal(LoanState.Borrowed, result.Status);
        Assert.Equal(1, book.AvailableCopies);
        await _uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Members_cannot_assign_books()
    {
        SignInAs(_member);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            CreateSut().AssignAsync(new AssignLoanRequest(1, _otherMember.Id, null)));
    }

    [Fact]
    public async Task Members_cannot_return_someone_elses_loan()
    {
        SignInAs(_member);
        var loan = Loan.Create(TestData.Book(), _otherMember, _otherMember, TestData.Now, 0, false).WithId(5);
        _loans.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns(loan);

        await Assert.ThrowsAsync<ForbiddenException>(() => CreateSut().ReturnAsync(5));
        Assert.Equal(LoanStatus.Borrowed, loan.Status);
    }

    [Fact]
    public async Task Librarians_can_process_any_return()
    {
        SignInAs(_librarian);
        var book = TestData.Book(copies: 1);
        var loan = Loan.Create(book, _otherMember, _otherMember, TestData.Now.AddDays(-20), 0, false).WithId(5);
        _loans.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns(loan);

        var result = await CreateSut().ReturnAsync(5);

        Assert.Equal(LoanState.Returned, result.Status);
        Assert.Equal(1, book.AvailableCopies);
        await _uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task My_loans_are_always_filtered_to_the_caller()
    {
        SignInAs(_member);
        _loans.SearchAsync(Arg.Any<LoanSearchQuery>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(new Lms.Application.Common.Models.PagedResult<Loan>([], 1, 10, 0));

        // A member trying to read another user's history through the "me" endpoint.
        await CreateSut().GetMyLoansAsync(new LoanSearchQuery { UserId = _otherMember.Id });

        await _loans.Received(1).SearchAsync(Arg.Is<LoanSearchQuery>(q => q.UserId == _member.Id),
            Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
    }
}
