namespace Leave.Api.Features.CancelLeave;

public enum CancelLeaveOutcome
{
    Cancelled,
    NotFound,
    NotPending,
    Forbidden
}

public record CancelLeaveResult(CancelLeaveOutcome Outcome);
