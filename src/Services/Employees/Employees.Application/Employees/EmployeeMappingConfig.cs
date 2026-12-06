using Employees.Domain.Entities;
using Mapster;

namespace Employees.Application.Employees;

// Mapster copies properties with the SAME name automatically (FirstName -> FirstName ...),
// and flattens Department.Name -> DepartmentName by itself.
// Here we only write the SPECIAL rules.
public class EmployeeMappingConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<Employee, EmployeeDto>()
            .Map(dto => dto.Id, e => e.Id.Value) // open the EmployeeId box
            .Map(dto => dto.ManagerId, e => e.ManagerId == null ? (Guid?)null : e.ManagerId.Value.Value)
            .Map(dto => dto.ManagerName, e => e.Manager == null ? null : e.Manager.FirstName + " " + e.Manager.LastName);
    }
}
