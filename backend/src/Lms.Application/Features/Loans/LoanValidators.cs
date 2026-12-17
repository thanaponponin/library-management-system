using FluentValidation;
using Lms.Application.Common.Validation;

namespace Lms.Application.Features.Loans;

public sealed class BorrowRequestValidator : AbstractValidator<BorrowRequest>
{
    public BorrowRequestValidator() => RuleFor(x => x.BookId).GreaterThan(0);
}

public sealed class AssignLoanRequestValidator : AbstractValidator<AssignLoanRequest>
{
    public AssignLoanRequestValidator()
    {
        RuleFor(x => x.BookId).GreaterThan(0);
        RuleFor(x => x.UserId).GreaterThan(0);
        RuleFor(x => x.LoanDays).InclusiveBetween(1, 90).When(x => x.LoanDays.HasValue);
    }
}

public sealed class LoanSearchQueryValidator : AbstractValidator<LoanSearchQuery>
{
    public LoanSearchQueryValidator()
    {
        this.ApplyPagingRules();
        RuleFor(x => x.Search).MaximumLength(200);
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.BorrowedTo).GreaterThanOrEqualTo(x => x.BorrowedFrom)
            .When(x => x.BorrowedFrom.HasValue && x.BorrowedTo.HasValue);
    }
}
