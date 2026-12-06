namespace Employees.Domain.ValueObjects;

// A "strongly typed" Id: an EmployeeId can't be mixed up with a DepartmentId (or any other Guid) by mistake.
public readonly record struct EmployeeId(Guid Value)
{
    public static EmployeeId New() => new(Guid.NewGuid());

    // Helper for the edges (commands use plain Guids): null stays null.
    public static EmployeeId? From(Guid? value) => value is null ? null : new EmployeeId(value.Value);

    public override string ToString() => Value.ToString();
}
