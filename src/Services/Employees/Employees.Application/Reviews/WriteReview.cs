using Employees.Application.Common;
using Employees.Application.Data;
using Employees.Domain.Entities;
using FluentValidation;
using MediatR;

namespace Employees.Application.Reviews;

// Save the content of a Draft (can be called many times).
public record WriteReviewCommand(ReviewCaller Caller, Guid Id, int? Rating, string? Strengths, string? Improvements, string? Goals)
    : IRequest<OperationResult>;

public class WriteReviewCommandValidator : AbstractValidator<WriteReviewCommand>
{
    public WriteReviewCommandValidator()
    {
        RuleFor(x => x.Rating).InclusiveBetween(PerformanceReview.MinRating, PerformanceReview.MaxRating).When(x => x.Rating is not null);
        RuleFor(x => x.Strengths).MaximumLength(PerformanceReview.TextMaxLength);
        RuleFor(x => x.Improvements).MaximumLength(PerformanceReview.TextMaxLength);
        RuleFor(x => x.Goals).MaximumLength(PerformanceReview.TextMaxLength);
    }
}

public class WriteReviewCommandHandler(IApplicationDbContext db) : IRequestHandler<WriteReviewCommand, OperationResult>
{
    public async Task<OperationResult> Handle(WriteReviewCommand request, CancellationToken ct)
    {
        if (await ReviewAccess.LoadAsync(db, request.Id, ct) is not var (review, employee))
            return OperationResult.NotFound("Review not found.");
        if (!ReviewAccess.CanWrite(request.Caller, employee))
            return OperationResult.Forbidden("Only the employee's manager (or an admin) can edit this review.");

        review.Write(request.Rating, request.Strengths, request.Improvements, request.Goals); // domain rules (Draft only)
        await db.SaveChangesAsync(ct);
        return OperationResult.Success();
    }
}
