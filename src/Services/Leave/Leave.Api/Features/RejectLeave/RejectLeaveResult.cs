namespace Leave.Api.Features.RejectLeave;

public enum RejectLeaveOutcome
{
    Rejected,
    NotFound,
    NotPending
}

public record RejectLeaveResult(RejectLeaveOutcome Outcome);
