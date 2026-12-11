using Employees.Application.Common;
using Employees.Application.Data;
using MediatR;

namespace Employees.Application.Reviews;

// Draft -> Submitted. The employee can now see it and gets an email (domain event -> integration event).
public record SubmitReviewCommand(ReviewCaller Caller, Guid Id) : IRequest<OperationResult>;

public class SubmitReviewCommandHandler(IApplicationDbContext db, TimeProvider clock) : IRequestHandler<SubmitReviewCommand, OperationResult>
{
    public async Task<OperationResult> Handle(SubmitReviewCommand request, CancellationToken ct)
    {
        if (await ReviewAccess.LoadAsync(db, request.Id, ct) is not var (review, employee))
            return OperationResult.NotFound("Review not found.");
        if (!ReviewAccess.CanWrite(request.Caller, employee))
            return OperationResult.Forbidden("Only the employee's manager (or an admin) can submit this review.");

        review.Submit(clock.GetUtcNow().UtcDateTime);
        await db.SaveChangesAsync(ct); // the interceptor dispatches PerformanceReviewSubmitted here
        return OperationResult.Success();
    }
}
