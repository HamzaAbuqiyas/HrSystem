using Employees.Domain.Exceptions;
using Employees.Domain.ValueObjects;

namespace Employees.UnitTests.Domain;

public class EmailTests
{
    [Fact]
    public void Create_TrimsAndLowercases()
    {
        var email = Email.Create("  Lina.Saleh@HrSystem.COM ");

        Assert.Equal("lina.saleh@hrsystem.com", email.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("no-at-sign")]
    [InlineData("@hrsystem.com")]
    [InlineData("lina@")]
    [InlineData("a@b@c.com")]
    public void Create_InvalidValue_ThrowsDomainException(string value)
    {
        Assert.Throws<DomainException>(() => Email.Create(value));
    }

    [Fact]
    public void Create_TooLong_ThrowsDomainException()
    {
        var tooLong = new string('a', Email.MaxLength) + "@x.com";

        Assert.Throws<DomainException>(() => Email.Create(tooLong));
    }

    [Fact]
    public void TwoEmailsWithSameValue_AreEqual() // a value object: compared by value, not by reference
    {
        Assert.Equal(Email.Create("a@b.com"), Email.Create("A@B.com"));
    }
}
