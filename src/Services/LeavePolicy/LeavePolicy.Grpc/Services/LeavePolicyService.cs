using Grpc.Core;
using LeavePolicy.Grpc.Data;
using Microsoft.EntityFrameworkCore;

namespace LeavePolicy.Grpc.Services;

// LeavePolicyProtoServiceBase is GENERATED from the .proto file.
// We only override the methods and write the logic.
public class LeavePolicyService(LeavePolicyContext db, ILogger<LeavePolicyService> logger)
    : LeavePolicyProtoService.LeavePolicyProtoServiceBase
{
    public override async Task<EntitlementModel> GetEntitlement(GetEntitlementRequest request, ServerCallContext context)
    {
        var entitlement = await db.Entitlements.AsNoTracking()
            .FirstOrDefaultAsync(e => e.LeaveType == request.LeaveType, context.CancellationToken);

        // gRPC has its own status codes (NotFound, InvalidArgument...), not HTTP 404/400.
        if (entitlement is null)
            throw new RpcException(new Status(StatusCode.NotFound, $"No policy for leave type '{request.LeaveType}'."));

        logger.LogInformation("Entitlement for {LeaveType}: {Days} days", entitlement.LeaveType, entitlement.DaysPerYear);
        return new EntitlementModel { LeaveType = entitlement.LeaveType, DaysPerYear = entitlement.DaysPerYear };
    }

    public override async Task<EntitlementModel> UpdateEntitlement(UpdateEntitlementRequest request, ServerCallContext context)
    {
        if (request.DaysPerYear < 0 || request.DaysPerYear > 365)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Days per year must be between 0 and 365."));

        var entitlement = await db.Entitlements
            .FirstOrDefaultAsync(e => e.LeaveType == request.LeaveType, context.CancellationToken)
            ?? throw new RpcException(new Status(StatusCode.NotFound, $"No policy for leave type '{request.LeaveType}'."));

        entitlement.DaysPerYear = request.DaysPerYear;
        await db.SaveChangesAsync(context.CancellationToken);

        return new EntitlementModel { LeaveType = entitlement.LeaveType, DaysPerYear = entitlement.DaysPerYear };
    }
}
