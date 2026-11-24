using Employees.Application.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Departments;

public class GetDepartmentByIdQueryHandler(IApplicationDbContext context) : IRequestHandler<GetDepartmentByIdQuery, DepartmentDto?>
{
 
    public async Task<DepartmentDto?> Handle(GetDepartmentByIdQuery request, CancellationToken cancellationToken)
    {
        return await context.Departments
            .Where(d => d.Id == request.Id)                  
            .Select(d => new DepartmentDto(d.Id, d.Name))    
            .FirstOrDefaultAsync(cancellationToken);         
    }
}
