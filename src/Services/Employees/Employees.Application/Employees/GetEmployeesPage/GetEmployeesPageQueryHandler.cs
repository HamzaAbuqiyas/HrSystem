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
            // "Starts with" (LIKE 'text%'), NOT "contains" (LIKE '%text%'): a leading % forces SQL Server to read every row,
            // a prefix can use the indexes (see EmployeeConfiguration). Trade-off: "mad" no longer finds "Ahmad".
            // Two words ("Layla Had") = first name + last name. Millions of rows / "contains" would need full-text search.
            var words = request.Search.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var first = words[0];
            query = words.Length == 2
                ? query.Where(e => e.FirstName.StartsWith(first) && e.LastName.StartsWith(words[1]))
                : query.Where(e => e.FirstName.StartsWith(first) || e.LastName.StartsWith(first) || e.Email.StartsWith(first) || e.JobTitle.StartsWith(first));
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
