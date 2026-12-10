using Employees.Domain.Entities;
using Employees.Domain.Exceptions;

namespace Employees.UnitTests.Domain;

public class DepartmentTests
{
    [Fact]
    public void Create_TrimsName()
    {
        Assert.Equal("Engineering", Department.Create("  Engineering ").Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptyName_ThrowsDomainException(string name)
    {
        Assert.Throws<DomainException>(() => Department.Create(name));
    }

    [Fact]
    public void Rename_TooLong_ThrowsDomainException()
    {
        var department = Department.Create("Engineering");

        Assert.Throws<DomainException>(() => department.Rename(new string('x', Department.NameMaxLength + 1)));
    }
}
