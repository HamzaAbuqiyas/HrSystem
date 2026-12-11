using Employees.Application.Common;
using Employees.Application.Data;
using Employees.Domain.Entities;
using Employees.Domain.ValueObjects;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Reviews;

// "Start a review of this employee for this quarter" -> a Draft.
public record StartReviewCommand(ReviewCaller Caller, Guid EmployeeId, int Year, int Quarter) : IRequest<OperationResult<ReviewDto>>;

public class StartReviewCommandValidator : AbstractValidator<StartReviewCommand>
{
    public StartReviewCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.Quarter).InclusiveBetween(1, 4);
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100);
    }
}

public class StartReviewCommandHandler(IApplicationDbContext db, TimeProvider clock)
    : IRequestHandler<StartReviewCommand, OperationResult<ReviewDto>>
{
    public async Task<OperationResult<ReviewDto>> Handle(StartReviewCommand request, CancellationToken ct)
    {
        var employeeId = new EmployeeId(request.EmployeeId);
        var employee = await db.Employees.FirstOrDefaultAsync(e => e.Id == employeeId, ct);
        if (employee is null || !employee.IsActive)
            return OperationResult<ReviewDto>.NotFound("Active employee not found.");

        if (!ReviewAccess.CanWrite(request.Caller, employee))
            return OperationResult<ReviewDto>.Forbidden("Only the employee's manager (or an admin) can review them.");

        if (await db.PerformanceReviews.AnyAsync(r => r.EmployeeId == employeeId && r.Year == request.Year && r.Quarter == request.Quarter, ct))
            return OperationResult<ReviewDto>.Conflict($"There is already a review for Q{request.Quarter} {request.Year}.");

        // The reviewer's name is copied (a snapshot), like on a signed paper.
        var reviewerName = request.Caller.Email;
        if (request.Caller.EmployeeId is { } callerId
            && await db.Employees.FirstOrDefaultAsync(e => e.Id == new EmployeeId(callerId), ct) is { } reviewer)
            reviewerName = $"{reviewer.FirstName} {reviewer.LastName}";

        var review = PerformanceReview.Start(employeeId, EmployeeId.From(request.Caller.EmployeeId), reviewerName,
            request.Year, request.Quarter, clock.GetUtcNow().UtcDateTime);

        db.PerformanceReviews.Add(review);
        await db.SaveChangesAsync(ct);
        return OperationResult<ReviewDto>.Success(ReviewAccess.ToDto(review, employee));
    }
}
