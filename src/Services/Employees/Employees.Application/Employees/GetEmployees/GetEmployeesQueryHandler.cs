using Employees.Application.Data;
using Employees.Domain.ValueObjects;
using Mapster;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Employees;

public class GetEmployeesQueryHandler(IApplicationDbContext context) : IRequestHandler<GetEmployeesQuery, List<EmployeeDto>>
{
    
    public async Task<List<EmployeeDto>> Handle(GetEmployeesQuery request, CancellationToken cancellationToken)
    {
        var employees = context.Employees.AsQueryable();

        if (!request.IncludeInactive)
            employees = employees.Where(x => x.IsActive);

        if (request.ManagerId is { } managerId)
        {
            var manager = new EmployeeId(managerId);
            employees = employees.Where(x => x.ManagerId == manager); // a WHERE in SQL: 20 rows, not 5,000
        }

        return await employees
            .OrderBy(e => e.LastName).ThenBy(e => e.FirstName)
            .ProjectToType<EmployeeDto>()
            .ToListAsync(cancellationToken);
    }
}
