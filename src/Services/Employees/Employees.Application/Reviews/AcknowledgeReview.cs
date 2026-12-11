using Employees.Application.Common;
using Employees.Application.Data;
using Employees.Domain.Entities;
using FluentValidation;
using MediatR;

namespace Employees.Application.Reviews;

// The employee: "I read my review" (+ an optional answer).
public record AcknowledgeReviewCommand(ReviewCaller Caller, Guid Id, string? Comment) : IRequest<OperationResult>;

public class AcknowledgeReviewCommandValidator : AbstractValidator<AcknowledgeReviewCommand>
{
    public AcknowledgeReviewCommandValidator() => RuleFor(x => x.Comment).MaximumLength(PerformanceReview.TextMaxLength);
}

public class AcknowledgeReviewCommandHandler(IApplicationDbContext db, TimeProvider clock) : IRequestHandler<AcknowledgeReviewCommand, OperationResult>
{
    public async Task<OperationResult> Handle(AcknowledgeReviewCommand request, CancellationToken ct)
    {
        if (await ReviewAccess.LoadAsync(db, request.Id, ct) is not var (review, _))
            return OperationResult.NotFound("Review not found.");

        // Only the reviewed employee, not their manager, not even an admin.
        if (request.Caller.EmployeeId != review.EmployeeId.Value)
            return OperationResult.Forbidden("Only the reviewed employee can acknowledge this review.");

        review.Acknowledge(request.Comment, clock.GetUtcNow().UtcDateTime);
        await db.SaveChangesAsync(ct);
        return OperationResult.Success();
    }
}
