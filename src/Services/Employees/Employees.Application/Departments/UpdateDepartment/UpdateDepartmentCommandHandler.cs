using Employees.Application.Common;
using Employees.Application.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Departments;

public class UpdateDepartmentCommandHandler(IApplicationDbContext context) : IRequestHandler<UpdateDepartmentCommand, OperationResult>
{
    public async Task<OperationResult> Handle(UpdateDepartmentCommand request, CancellationToken cancellationToken)
    {
        var department = await context.Departments.FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);

        if (department is null)
            return OperationResult.NotFound($"Department {request.Id} was not found.");

        var name = request.Name.Trim();
        if (await context.Departments.AnyAsync(d => d.Name == name && d.Id != request.Id, cancellationToken))
            return OperationResult.Conflict($"A department named '{name}' already exists.");

        department.Rename(name);
        await context.SaveChangesAsync(cancellationToken);

        return OperationResult.Success();
    }
}
