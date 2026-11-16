using Leave.Api.Domain;

namespace Leave.Api.Features.ApproveLeave;


public enum ApproveLeaveOutcome
{
Approved ,
NotFound,
NotPending

}
public record ApproveLeaveResult(ApproveLeaveOutcome Outcome);