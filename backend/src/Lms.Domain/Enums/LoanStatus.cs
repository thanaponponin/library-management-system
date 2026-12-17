namespace Lms.Domain.Enums;

/// <summary>Persisted loan state. "Overdue" is derived from <see cref="Borrowed"/> and the due date.</summary>
public enum LoanStatus
{
    Borrowed = 1,
    Returned = 2,
}
