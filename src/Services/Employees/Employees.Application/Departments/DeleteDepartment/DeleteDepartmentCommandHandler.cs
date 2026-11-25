using Employees.Application.Common;
using Employees.Application.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Departments;

public class DeleteDepartmentCommandHandler(IApplicationDbContext context) : IRequestHandler<DeleteDepartmentCommand, OperationResult>
{
    public async Task<OperationResult> Handle(DeleteDepartmentCommand request, CancellationToken cancellationToken)
    {
        var department = await context.Departments.FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);

        if (department is null)
        {
            return OperationResult.NotFound($"Department {request.Id} was not found.");
        }

 
        if (await context.Employees.AnyAsync(e => e.DepartmentId == request.Id, cancellationToken))
        {
            return OperationResult.Conflict("The department still has employees. Move them to another department first.");
        }

        context.Departments.Remove(department);
        await context.SaveChangesAsync(cancellationToken);

        return OperationResult.Success();
    }
}
