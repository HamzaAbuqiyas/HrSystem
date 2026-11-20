using Carter;
namespace Leave.Api.Features.GetLeaveById
{
    public class GetLeaveByIdEndpoint : ICarterModule
    {
        public void AddRoutes(IEndpointRouteBuilder app)
        {
           app.MapGet("/api/leaves/{id:guid}",async(Guid id,GetLeaveByIdHandler handler,CancellationToken cancellationToken)=>{

               var result = await handler.HandleAsync(id, cancellationToken);
               
               if (result == null) {
                   return Results.NotFound("Not Found");
               }
               return Results.Ok(result);
           
           });
        }
    }
}
