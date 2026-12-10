using Leave.Api.Domain;

namespace Leave.Api.Features.RequestLeave;

public enum RequestLeaveOutcome
{
    Created,
    InvalidDates,
    Overlap,
    NotEnoughDays
}


public record RequestLeaveResult(RequestLeaveOutcome Outcome, LeaveRequest? Leave = null, string? Message = null);
