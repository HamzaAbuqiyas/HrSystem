using Employees.Application.Data;
using Mapster;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Departments;


public class GetDepartmentsQueryHandler(IApplicationDbContext context) : IRequestHandler<GetDepartmentsQuery, List<DepartmentDto>>
{
    public async Task<List<DepartmentDto>> Handle(GetDepartmentsQuery request, CancellationToken cancellationToken) {
        
        return await context.Departments
            .OrderBy(x => x.Name)
            .ProjectToType<DepartmentDto>()
            .ToListAsync(cancellationToken);
    }

        

}