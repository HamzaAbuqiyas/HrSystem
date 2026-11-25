using Employees.Application.Common;
using Employees.Application.Data;
using Employees.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Departments;

public class CreateDepartmentCommandHandler(IApplicationDbContext context) : IRequestHandler<CreateDepartmentCommand, OperationResult<DepartmentDto>>
{
    public async Task<OperationResult<DepartmentDto>> Handle(CreateDepartmentCommand request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();  

        if (await context.Departments.AnyAsync(d => d.Name == name, cancellationToken))
            return OperationResult<DepartmentDto>.Conflict($"A department named '{name}' already exists.");

        var department = new Department
        {
            Id = Guid.NewGuid(),
            Name = name
        };

        context.Departments.Add(department);
        await context.SaveChangesAsync(cancellationToken);

        return OperationResult<DepartmentDto>.Success(new DepartmentDto(department.Id, department.Name));
    }
}
