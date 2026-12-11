using Employees.Application.Data;
using Mapster;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Employees;

public class GetEmployeesPageQueryHandler(IApplicationDbContext context) : IRequestHandler<GetEmployeesPageQuery, PagedResult<EmployeeDto>>
{
    public const int MaxPageSize = 100;

    public async Task<PagedResult<EmployeeDto>> Handle(GetEmployeesPageQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, MaxPageSize); // the client can't ask for "everything"

        var query = context.Employees.AsQueryable();
        if (!request.IncludeInactive) query = query.Where(e => e.IsActive);
        if (request.DepartmentId is { } departmentId) query = query.Where(e => e.DepartmentId == departmentId);
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var text = request.Search.Trim();
            // LIKE '%text%' in SQL (Contains). Fine for thousands of rows; millions would need full-text search.
            query = query.Where(e => (e.FirstName + " " + e.LastName).Contains(text) || e.Email.Contains(text) || e.JobTitle.Contains(text));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(e => e.LastName).ThenBy(e => e.FirstName).ThenBy(e => e.Id)   // a STABLE order, or pages overlap
            .Skip((page - 1) * pageSize).Take(pageSize)                            // OFFSET ... FETCH NEXT ... in SQL
            .ProjectToType<EmployeeDto>()
            .ToListAsync(cancellationToken);

        return new PagedResult<EmployeeDto>(items, total, page, pageSize);
    }
}
