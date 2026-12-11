using Employees.Application.Data;
using Employees.Domain.ValueObjects;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Employees;

public class GetOrgChartQueryHandler(IApplicationDbContext context) : IRequestHandler<GetOrgChartQuery, List<OrgChartNode>>
{
    public Task<List<OrgChartNode>> Handle(GetOrgChartQuery request, CancellationToken cancellationToken)
    {
        var active = context.Employees.Where(e => e.IsActive);

        // Top level: no manager, or a manager who left (inactive). Otherwise: that manager's direct reports.
        var level = request.ManagerId is { } managerId
            ? active.Where(e => e.ManagerId == new EmployeeId(managerId))
            : active.Where(e => e.ManagerId == null || !active.Any(m => m.Id == e.ManagerId));

        return level
            .OrderBy(e => e.LastName).ThenBy(e => e.FirstName)
            .Select(e => new OrgChartNode(
                e.Id.Value, e.FirstName + " " + e.LastName, e.JobTitle, e.Department.Name,
                active.Count(r => r.ManagerId == e.Id)))            // how many below: a sub-query, still ONE SQL statement
            .ToListAsync(cancellationToken);
    }
}
