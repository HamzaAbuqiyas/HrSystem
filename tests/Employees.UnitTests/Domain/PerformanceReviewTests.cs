using Employees.Domain.Entities;
using Employees.Domain.Events;
using Employees.Domain.Exceptions;
using Employees.Domain.ValueObjects;

namespace Employees.UnitTests.Domain;

public class PerformanceReviewTests
{
    private static readonly DateTime Now = new(2026, 12, 11, 10, 0, 0, DateTimeKind.Utc);
    private static readonly EmployeeId Employee = EmployeeId.New();
    private static readonly EmployeeId Manager = EmployeeId.New();

    private static PerformanceReview Draft() => PerformanceReview.Start(Employee, Manager, "Mona Haddad", 2026, 4, Now);

    [Fact]
    public void Start_CreatesADraft()
    {
        var review = Draft();

        Assert.Equal(ReviewStatus.Draft, review.Status);
        Assert.Empty(review.DomainEvents);
    }

    [Fact]
    public void Start_ReviewingYourself_Throws() =>
        Assert.Throws<DomainException>(() => PerformanceReview.Start(Employee, Employee, "Me", 2026, 4, Now));

    [Fact]
    public void Start_InvalidQuarter_Throws() =>
        Assert.Throws<DomainException>(() => PerformanceReview.Start(Employee, Manager, "Mona", 2026, 5, Now));

    [Fact]
    public void Submit_WithoutRating_Throws()
    {
        var review = Draft();
        review.Write(null, "Great teammate", null, null);

        Assert.Throws<DomainException>(() => review.Submit(Now));
    }

    [Fact]
    public void Submit_RaisesDomainEvent_AndLocksTheReview()
    {
        var review = Draft();
        review.Write(4, "Great teammate", "Write more tests", "Lead a feature");

        review.Submit(Now);

        Assert.Equal(ReviewStatus.Submitted, review.Status);
        var submitted = Assert.IsType<PerformanceReviewSubmitted>(Assert.Single(review.DomainEvents));
        Assert.Equal(4, submitted.Rating);
        Assert.Throws<DomainException>(() => review.Write(5, "changed", null, null));
    }

    [Fact]
    public void Acknowledge_OnlyAfterSubmit()
    {
        var review = Draft();
        Assert.Throws<DomainException>(() => review.Acknowledge("ok", Now));

        review.Write(3, "Reliable", null, null);
        review.Submit(Now);
        review.Acknowledge("  Thanks!  ", Now);

        Assert.Equal(ReviewStatus.Acknowledged, review.Status);
        Assert.Equal("Thanks!", review.EmployeeComment);
    }

    [Fact]
    public void Write_RatingOutOfRange_Throws() =>
        Assert.Throws<DomainException>(() => Draft().Write(6, "x", null, null));
}
