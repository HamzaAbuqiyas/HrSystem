using Grpc.Core;
using LeavePolicy.Grpc;

namespace Leave.IntegrationTests;

// The generated gRPC client has VIRTUAL methods, so a test can replace it with a fake:
// no LeavePolicy service needed. Every leave type gives 10 days per year here.
public class FakeLeavePolicyClient : LeavePolicyProtoService.LeavePolicyProtoServiceClient
{
    public const int DaysPerYear = 10;

    public override AsyncUnaryCall<EntitlementModel> GetEntitlementAsync(GetEntitlementRequest request, CallOptions options) =>
        new(Task.FromResult(new EntitlementModel { LeaveType = request.LeaveType, DaysPerYear = DaysPerYear }),
            Task.FromResult(new Metadata()),
            () => Status.DefaultSuccess,
            () => [],
            () => { });
}
