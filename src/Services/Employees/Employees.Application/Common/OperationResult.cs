namespace Employees.Application.Common;

public enum OperationStatus
{
    Success,
    NotFound,
    Conflict,
    Invalid,
    Forbidden
}

// The answer a service gives back: did it work, and if not, why.
// The controller turns the status into an HTTP code (200, 404, 409, 400).
public record OperationResult(OperationStatus Status, string? Error = null)
{
    public static OperationResult Success() => new(OperationStatus.Success);
    public static OperationResult NotFound(string error) => new(OperationStatus.NotFound, error);
    public static OperationResult Conflict(string error) => new(OperationStatus.Conflict, error);
    public static OperationResult Invalid(string error) => new(OperationStatus.Invalid, error);
    public static OperationResult Forbidden(string error) => new(OperationStatus.Forbidden, error);
}

public record OperationResult<T>(OperationStatus Status, T? Value = default, string? Error = null)
{
    public static OperationResult<T> Success(T value) => new(OperationStatus.Success, value);
    public static OperationResult<T> NotFound(string error) => new(OperationStatus.NotFound, Error: error);
    public static OperationResult<T> Conflict(string error) => new(OperationStatus.Conflict, Error: error);
    public static OperationResult<T> Invalid(string error) => new(OperationStatus.Invalid, Error: error);
    public static OperationResult<T> Forbidden(string error) => new(OperationStatus.Forbidden, Error: error);
}
