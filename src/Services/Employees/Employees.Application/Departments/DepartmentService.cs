using Employees.Application.Common;
using Employees.Application.Data;
using Employees.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Departments;

public class DepartmentService(IApplicationDbContext context)
{
    public async Task<List<DepartmentDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await context.Departments
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentDto(d.Id, d.Name))
            .ToListAsync(cancellationToken);
    }

    public async Task<DepartmentDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await context.Departments
            .Where(d => d.Id == id)
            .Select(d => new DepartmentDto(d.Id, d.Name))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<OperationResult<DepartmentDto>> CreateAsync(CreateDepartmentRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();

        // Check before saving, so the client gets a clear 409 instead of a database error.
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

    public async Task<OperationResult> UpdateAsync(Guid id, UpdateDepartmentRequest request, CancellationToken cancellationToken)
    {
        var department = await context.Departments.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
        if (department is null)
            return OperationResult.NotFound($"Department {id} was not found.");

        var name = request.Name.Trim();

        if (await context.Departments.AnyAsync(d => d.Name == name && d.Id != id, cancellationToken))
            return OperationResult.Conflict($"A department named '{name}' already exists.");

        department.Name = name;
        await context.SaveChangesAsync(cancellationToken);
        return OperationResult.Success();
    }

    public async Task<OperationResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var department = await context.Departments.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
        if (department is null)
            return OperationResult.NotFound($"Department {id} was not found.");

        // OnDelete(Restrict): SQL Server would refuse anyway. Inactive employees count too,
        // because their rows still point to this department.
        if (await context.Employees.AnyAsync(e => e.DepartmentId == id, cancellationToken))
            return OperationResult.Conflict("The department still has employees. Move them to another department first.");

        context.Departments.Remove(department);
        await context.SaveChangesAsync(cancellationToken);
        return OperationResult.Success();
    }
}
