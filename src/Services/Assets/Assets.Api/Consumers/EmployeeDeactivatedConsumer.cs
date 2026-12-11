using Assets.Api.Data;
using Assets.Api.Endpoints;
using BuildingBlocks.Messaging.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Assets.Api.Consumers;

// An employee left (Employees published it). Their equipment comes back automatically.
// Nobody had to remember to tell the Assets team: that's the point of events.
public class EmployeeDeactivatedConsumer(AssetsContext db, ILogger<EmployeeDeactivatedConsumer> logger) : IConsumer<EmployeeDeactivatedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<EmployeeDeactivatedIntegrationEvent> context)
    {
        var assets = await db.Assets.Where(a => a.AssignedToEmployeeId == context.Message.EmployeeId).ToListAsync(context.CancellationToken);
        foreach (var asset in assets)
            await AssetEndpoints.ReturnAsync(db, asset, "Returned automatically: the employee left the company.", context.CancellationToken);

        await db.SaveChangesAsync(context.CancellationToken);
        if (assets.Count > 0)
            logger.LogInformation("Employee {EmployeeId} left: {Count} assets returned", context.Message.EmployeeId, assets.Count);
    }
}
