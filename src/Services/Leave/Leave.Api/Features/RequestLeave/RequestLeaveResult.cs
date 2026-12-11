using Leave.Api.Domain;

namespace Leave.Api.Features.RequestLeave;

public enum RequestLeaveOutcome
{
    Created,
    InvalidDates,
    Overlap,
    NotEnoughDays,
    NoWorkingDays,
    UnknownType,
    PolicyUnavailable
}


public record RequestLeaveResult(RequestLeaveOutcome Outcome, LeaveRequest? Leave = null, string? Message = null);
