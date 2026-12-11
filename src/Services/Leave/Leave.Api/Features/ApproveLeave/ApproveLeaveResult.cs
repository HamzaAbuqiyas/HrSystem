namespace Leave.Api.Features.ApproveLeave;

public enum ApproveLeaveOutcome
{
    Approved,
    NotFound,
    NotPending,
    NotYourTeam
}

public record ApproveLeaveResult(ApproveLeaveOutcome Outcome);
