namespace Leave.Api.Features.RejectLeave;

public enum RejectLeaveOutcome
{
    Rejected,
    NotFound,
    NotPending,
    NotYourTeam
}

public record RejectLeaveResult(RejectLeaveOutcome Outcome);
