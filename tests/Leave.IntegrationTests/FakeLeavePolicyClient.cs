using Grpc.Core;
using LeavePolicy.Grpc;

namespace Leave.IntegrationTests;

// The generated gRPC client has VIRTUAL methods, so a test can replace it with a fake:
// no LeavePolicy service needed. Every leave type gives 10 days per year, the weekend is Friday + Saturday,
// and 2027-05-25 is a public holiday.
public class FakeLeavePolicyClient : LeavePolicyProtoService.LeavePolicyProtoServiceClient
{
    public const int DaysPerYear = 10;

    public override AsyncUnaryCall<EntitlementModel> GetEntitlementAsync(GetEntitlementRequest request, CallOptions options) =>
        Call(Model(request.LeaveType));

    public override AsyncUnaryCall<EntitlementList> GetEntitlementsAsync(GetEntitlementsRequest request, CallOptions options)
    {
        var list = new EntitlementList();
        foreach (var type in new[] { "Annual", "Sick", "Unpaid" })
            list.Entitlements.Add(Model(type));
        return Call(list);
    }

    public override AsyncUnaryCall<WorkCalendar> GetWorkCalendarAsync(GetWorkCalendarRequest request, CallOptions options)
    {
        var calendar = new WorkCalendar { Year = request.Year };
        calendar.WeekendDays.Add((int)DayOfWeek.Friday);
        calendar.WeekendDays.Add((int)DayOfWeek.Saturday);
        if (request.Year == 2027)
            calendar.Holidays.Add(new PublicHolidayModel { Date = "2027-05-25", Name = "Independence Day" });
        return Call(calendar);
    }

    // "Unpaid" is the only unpaid type, like the default seed data.
    private static EntitlementModel Model(string type) =>
        new() { LeaveType = type, DaysPerYear = DaysPerYear, IsPaid = type != "Unpaid", IsActive = true };

    private static AsyncUnaryCall<T> Call<T>(T response) =>
        new(Task.FromResult(response), Task.FromResult(new Metadata()), () => Status.DefaultSuccess, () => [], () => { });
}
