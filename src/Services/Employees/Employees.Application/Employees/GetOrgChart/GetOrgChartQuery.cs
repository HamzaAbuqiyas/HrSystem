using MediatR;

namespace Employees.Application.Employees;

// The company as a tree: the people without a manager are the roots, everyone else hangs under their manager.
public record GetOrgChartQuery : IRequest<List<OrgChartNode>>;

public record OrgChartNode(Guid Id, string Name, string JobTitle, string DepartmentName, List<OrgChartNode> Reports);
