using Employees.Application.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Employees;

public class GetOrgChartQueryHandler(IApplicationDbContext context) : IRequestHandler<GetOrgChartQuery, List<OrgChartNode>>
{
    public async Task<List<OrgChartNode>> Handle(GetOrgChartQuery request, CancellationToken cancellationToken)
    {
        // ONE query for everybody (no query per level), then the tree is built in memory.
        var people = await context.Employees
            .Where(e => e.IsActive)
            .OrderBy(e => e.LastName).ThenBy(e => e.FirstName)
            .Select(e => new
            {
                Id = e.Id.Value,
                ManagerId = e.ManagerId == null ? (Guid?)null : e.ManagerId.Value.Value,
                Name = e.FirstName + " " + e.LastName,
                e.JobTitle,
                DepartmentName = e.Department.Name
            })
            .ToListAsync(cancellationToken);

        var activeIds = people.Select(p => p.Id).ToHashSet();
        var reportsByManager = people
            .Where(p => p.ManagerId is not null && activeIds.Contains(p.ManagerId.Value))
            .ToLookup(p => p.ManagerId!.Value);

        OrgChartNode Build(Guid id, string name, string jobTitle, string department) =>
            new(id, name, jobTitle, department,
                reportsByManager[id].Select(r => Build(r.Id, r.Name, r.JobTitle, r.DepartmentName)).ToList());

        // Roots: no manager, or a manager who is no longer active.
        return people
            .Where(p => p.ManagerId is null || !activeIds.Contains(p.ManagerId.Value))
            .Select(p => Build(p.Id, p.Name, p.JobTitle, p.DepartmentName))
            .ToList();
    }
}
