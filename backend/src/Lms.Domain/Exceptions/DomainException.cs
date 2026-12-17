namespace Lms.Domain.Exceptions;

/// <summary>Raised when an operation would break a business rule (e.g. borrowing an unavailable book).</summary>
public class DomainException(string message, string code = "business_rule_violation") : Exception(message)
{
    public string Code { get; } = code;
}
