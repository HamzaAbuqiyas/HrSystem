using MediatR;

namespace Employees.Application.Employees;

// ONE level of the org chart: the top (ManagerId = null) or one manager's direct reports.
// The UI loads the next level only when you open a node: 5,000 people are never sent at once.
public record GetOrgChartQuery(Guid? ManagerId = null) : IRequest<List<OrgChartNode>>;

public record OrgChartNode(Guid Id, string Name, string JobTitle, string DepartmentName, int ReportCount);
