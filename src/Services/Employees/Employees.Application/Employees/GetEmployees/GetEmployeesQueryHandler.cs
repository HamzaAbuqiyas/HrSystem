using Employees.Application.Data;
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

        return await employees
            .OrderBy(e => e.LastName).ThenBy(e => e.FirstName)
            .ProjectToType<EmployeeDto>()
            .ToListAsync(cancellationToken);
    }
}
