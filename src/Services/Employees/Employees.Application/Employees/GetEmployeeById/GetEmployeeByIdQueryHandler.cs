using Employees.Application.Data;
using Employees.Domain.ValueObjects;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Employees;

public class GetEmployeeByIdQueryHandler(IApplicationDbContext context) : IRequestHandler<GetEmployeeByIdQuery, EmployeeDto?>
{
    public Task<EmployeeDto?> Handle(GetEmployeeByIdQuery request, CancellationToken cancellationToken)
    {
        var id = new EmployeeId(request.Id);

        return context.Employees
            .Where(e => e.Id == id)                  // each employee e -> keep the one with the ticket's Id
            .Select(EmployeeMappings.ToDto)          // entity -> DTO
            .FirstOrDefaultAsync(cancellationToken); // one, or null
    }
}
