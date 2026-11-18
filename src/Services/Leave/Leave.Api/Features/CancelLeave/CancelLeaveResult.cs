namespace Leave.Api.Features.CancelLeave;

public enum CancelLeaveOutcome
{
    Cancelled,
    NotFound,
    NotPending
}

public record CancelLeaveResult(CancelLeaveOutcome Outcome);
