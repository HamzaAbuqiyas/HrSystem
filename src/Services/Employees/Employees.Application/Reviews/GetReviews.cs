using Employees.Application.Common;
using Employees.Application.Data;
using Employees.Domain.Entities;
using Employees.Domain.ValueObjects;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Reviews;

public enum ReviewScope { Mine, Team }

// Mine = reviews ABOUT me (submitted only). Team = reviews I can write (my direct reports; admin: everybody).
public record GetReviewsQuery(ReviewCaller Caller, ReviewScope Scope) : IRequest<List<ReviewDto>>;

public record GetReviewByIdQuery(ReviewCaller Caller, Guid Id) : IRequest<OperationResult<ReviewDto>>;

public class GetReviewsQueryHandler(IApplicationDbContext db) : IRequestHandler<GetReviewsQuery, List<ReviewDto>>
{
    public async Task<List<ReviewDto>> Handle(GetReviewsQuery request, CancellationToken ct)
    {
        IQueryable<PerformanceReview> query = db.PerformanceReviews.AsNoTracking();

        if (request.Scope == ReviewScope.Mine)
        {
            if (request.Caller.EmployeeId is not { } me)
                return [];
            var myId = new EmployeeId(me);
            query = query.Where(r => r.EmployeeId == myId && r.Status != ReviewStatus.Draft);
        }
        else if (!request.Caller.IsAdmin)
        {
            if (request.Caller.EmployeeId is not { } me)
                return [];
            var managerId = new EmployeeId(me);
            var reportIds = await db.Employees.Where(e => e.ManagerId == managerId).Select(e => e.Id).ToListAsync(ct);
            query = query.Where(r => reportIds.Contains(r.EmployeeId));
        }

        var reviews = await query.OrderByDescending(r => r.Year).ThenByDescending(r => r.Quarter).ToListAsync(ct);

        // Names in ONE extra query (not one query per review).
        var ids = reviews.Select(r => r.EmployeeId).Distinct().ToList();
        var names = await db.Employees.Where(e => ids.Contains(e.Id))
            .ToDictionaryAsync(e => e.Id, e => e.FirstName + " " + e.LastName, ct);

        return reviews.Select(r => ReviewAccess.ToDto(r, names.GetValueOrDefault(r.EmployeeId, "?"))).ToList();
    }
}

public class GetReviewByIdQueryHandler(IApplicationDbContext db) : IRequestHandler<GetReviewByIdQuery, OperationResult<ReviewDto>>
{
    public async Task<OperationResult<ReviewDto>> Handle(GetReviewByIdQuery request, CancellationToken ct)
    {
        // Not visible = "not found" (don't even tell that a draft exists).
        if (await ReviewAccess.LoadAsync(db, request.Id, ct) is not var (review, employee)
            || !ReviewAccess.CanRead(request.Caller, review, employee))
            return OperationResult<ReviewDto>.NotFound("Review not found.");

        return OperationResult<ReviewDto>.Success(ReviewAccess.ToDto(review, employee));
    }
}
