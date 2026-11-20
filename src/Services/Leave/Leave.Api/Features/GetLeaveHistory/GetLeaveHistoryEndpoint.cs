using Carter;

namespace Leave.Api.Features.GetLeaveHistory;

public class GetLeaveHistoryEndpoint : ICarterModule
{



        public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/leaves", async(Guid employeeId, GetLeaveHistoryHandler handler, CancellationToken cancellationToken) => { 
        
        var result=await handler.HandleAsync(employeeId, cancellationToken);

            return Results.Ok(result);
        }); 
        
    }
}

