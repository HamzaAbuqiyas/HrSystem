using Employees.Application.Common;

namespace Employees.Api.Common;

// One place that turns an OperationStatus (from a handler's envelope) into an HTTP status code.
// Used by every controller (before, each controller had its own copy).
public static class StatusCodeMapper
{
    public static int ToStatusCode(OperationStatus status) => status switch
    {
        OperationStatus.NotFound => StatusCodes.Status404NotFound,
        OperationStatus.Conflict => StatusCodes.Status409Conflict,
        OperationStatus.Invalid => StatusCodes.Status400BadRequest,
        OperationStatus.Forbidden => StatusCodes.Status403Forbidden,
        _ => StatusCodes.Status500InternalServerError
    };
}
