using BuildingBlocks.Messaging.Events;
using BuildingBlocks.ReferenceData;
using Development.Api.Data;
using Development.Api.Endpoints;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Development.Api.Consumers;

// A new hire gets every MANDATORY course automatically, due in N days (the "MandatoryTrainingDueDays" setting).
// Safe to receive twice: AssignAsync refuses a second open enrollment for the same course.
public class AssignMandatoryTrainingConsumer(DevelopmentContext db, ILogger<AssignMandatoryTrainingConsumer> logger) : IConsumer<EmployeeCreatedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<EmployeeCreatedIntegrationEvent> context)
    {
        var e = context.Message;
        var due = DateOnly.FromDateTime(e.OccurredOnUtc).AddDays((int)await db.NumberSettingAsync("MandatoryTrainingDueDays", context.CancellationToken));
        var mandatory = await db.Courses.Where(c => c.Mandatory && c.IsActive).Select(c => c.Id).ToListAsync(context.CancellationToken);

        var assigned = new List<Development.Api.Models.Enrollment>();
        foreach (var courseId in mandatory)
            if ((await TrainingRules.AssignAsync(db, courseId, e.EmployeeId, $"{e.FirstName} {e.LastName}", due, context.CancellationToken)).Enrollment is { } enrollment)
                assigned.Add(enrollment);
        await db.SaveChangesAsync(context.CancellationToken);

        foreach (var enrollment in assigned)
            await context.Publish(new TrainingAssignedIntegrationEvent(enrollment.Id, e.EmployeeId, enrollment.Course!.Title, true, due), context.CancellationToken);
        logger.LogInformation("{Name} was hired: {Count} mandatory courses assigned", $"{e.FirstName} {e.LastName}", assigned.Count);
    }
}
