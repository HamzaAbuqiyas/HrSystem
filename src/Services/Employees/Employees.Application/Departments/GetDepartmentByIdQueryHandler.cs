using Employees.Application.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Departments;

public class GetDepartmentByIdQueryHandler(IApplicationDbContext context) : IRequestHandler<GetDepartmentByIdQuery, DepartmentDto?>
{
    // MediatR calls this with: 1) the message, 2) the token
    public async Task<DepartmentDto?> Handle(GetDepartmentByIdQuery request, CancellationToken cancellationToken)
    {
        return await context.Departments
            .Where(d => d.Id == request.Id)                  
            .Select(d => new DepartmentDto(d.Id, d.Name))    
            .FirstOrDefaultAsync(cancellationToken);         
    }
}
