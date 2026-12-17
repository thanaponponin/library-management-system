namespace Lms.Application.Common.Exceptions;

/// <summary>
/// Application-level exceptions. The API maps each type to one HTTP status code in a single place
/// (the global exception handler), so services never deal with HTTP concerns.
/// </summary>
public abstract class AppException(string message, Exception? inner = null) : Exception(message, inner);

public sealed class NotFoundException(string entity, object key)
    : AppException($"{entity} '{key}' was not found.");

public sealed class ConflictException(string message) : AppException(message);

public sealed class ForbiddenException(string message = "You do not have permission to perform this action.")
    : AppException(message);

public sealed class AuthenticationFailedException(string message = "Invalid username or password.")
    : AppException(message);

/// <summary>The record was changed by someone else between read and write (optimistic concurrency).</summary>
public sealed class ConcurrencyException(
    string message = "The record was modified by another user. Please reload and try again.", Exception? inner = null)
    : AppException(message, inner);
