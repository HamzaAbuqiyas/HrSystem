using Employees.Application.Data;
using Employees.Domain.ValueObjects;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Employees;

public class LookupEmployeesQueryHandler(IApplicationDbContext context) : IRequestHandler<LookupEmployeesQuery, List<EmployeeNameDto>>
{
    public const int MaxIds = 500;

    public Task<List<EmployeeNameDto>> Handle(LookupEmployeesQuery request, CancellationToken cancellationToken)
    {
        var ids = request.Ids.Distinct().Take(MaxIds).Select(id => new EmployeeId(id)).ToList();
        return context.Employees.AsNoTracking()
            .Where(e => ids.Contains(e.Id))                         // WHERE Id IN (...)
            .Select(e => new EmployeeNameDto(e.Id.Value, e.FirstName, e.LastName, e.JobTitle, e.DepartmentId, e.Department.Name))
            .ToListAsync(cancellationToken);
    }
}
