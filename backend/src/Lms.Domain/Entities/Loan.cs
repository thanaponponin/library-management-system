using Lms.Domain.Common;
using Lms.Domain.Enums;
using Lms.Domain.Exceptions;

namespace Lms.Domain.Entities;

/// <summary>A borrowing transaction. Never deleted: together, loans form the transaction history.</summary>
public class Loan : Entity
{
    public const int DefaultLoanDays = 14;
    public const int MaxActiveLoansPerUser = 5;

    private Loan() { }

    private Loan(Book book, User borrower, User issuedBy, DateTime borrowedAt, int loanDays)
    {
        BookId = book.Id;
        Book = book;
        UserId = borrower.Id;
        User = borrower;
        IssuedById = issuedBy.Id;
        BorrowedAt = borrowedAt;
        DueDate = borrowedAt.AddDays(loanDays);
        Status = LoanStatus.Borrowed;
    }

    public int BookId { get; private set; }
    public Book? Book { get; private set; }

    public int UserId { get; private set; }
    public User? User { get; private set; }

    /// <summary>The person who recorded the loan: the borrower themself, or a librarian who assigned the book.</summary>
    public int IssuedById { get; private set; }
    public User? IssuedBy { get; private set; }

    public int? ReturnProcessedById { get; private set; }
    public User? ReturnProcessedBy { get; private set; }

    public DateTime BorrowedAt { get; private set; }
    public DateTime DueDate { get; private set; }
    public DateTime? ReturnedAt { get; private set; }
    public LoanStatus Status { get; private set; }

    public bool IsOverdue(DateTime now) => Status == LoanStatus.Borrowed && now > DueDate;

    /// <summary>Creates a loan and takes one copy of the book out of the inventory.</summary>
    public static Loan Create(Book book, User borrower, User issuedBy, DateTime now, int activeLoansOfBorrower,
        bool borrowerAlreadyHasThisBook, int loanDays = DefaultLoanDays)
    {
        if (!borrower.IsActive)
            throw new DomainException("The borrower's account is inactive.", "user_inactive");
        if (borrowerAlreadyHasThisBook)
            throw new DomainException($"{borrower.FullName} already has a copy of '{book.Title}'.", "already_borrowed");
        if (activeLoansOfBorrower >= MaxActiveLoansPerUser)
            throw new DomainException(
                $"Borrowing limit reached: a member may hold at most {MaxActiveLoansPerUser} books at a time.", "loan_limit");
        if (loanDays is < 1 or > 90)
            throw new DomainException("Loan period must be between 1 and 90 days.", "invalid_loan_period");

        book.CheckOut();
        return new Loan(book, borrower, issuedBy, now, loanDays);
    }

    /// <summary>Closes the loan and puts the copy back into the inventory.</summary>
    public void Return(User processedBy, DateTime now)
    {
        if (Status == LoanStatus.Returned)
            throw new DomainException("This loan has already been returned.", "already_returned");
        if (Book is null)
            throw new InvalidOperationException("Book must be loaded to process a return.");

        Book.CheckIn();
        Status = LoanStatus.Returned;
        ReturnedAt = now;
        ReturnProcessedById = processedBy.Id;
        ReturnProcessedBy = processedBy;
    }
}
