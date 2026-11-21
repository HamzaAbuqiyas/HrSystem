using Carter;
namespace Leave.Api.Features.CancelLeave
{
    public class CancelLeaveEndpoint : ICarterModule
    {
        public void AddRoutes(IEndpointRouteBuilder app)
        { 
        app.MapPost("/api/leaves/{id:guid}/cancel", async(Guid id, CancellationToken cancellationToken , CancelLeaveHandler handler)=>{

            var result = await handler.HandleAsync(id, cancellationToken);

          
            if (result.Outcome == CancelLeaveOutcome.NotFound) {
                return Results.NotFound();
            }

            if (result.Outcome == CancelLeaveOutcome.NotPending)
            {
                return Results.Conflict("Only pending leaves can be cancelled.");
            }

            return Results.NoContent();
        });



        }
    }
}
