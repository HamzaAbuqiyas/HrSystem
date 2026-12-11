using System.Globalization;
using Grpc.Core;
using LeavePolicy.Grpc.Data;
using LeavePolicy.Grpc.Models;
using Microsoft.EntityFrameworkCore;

namespace LeavePolicy.Grpc.Services;

// LeavePolicyProtoServiceBase is GENERATED from the .proto file.
// We only override the methods and write the logic.
public class LeavePolicyService(LeavePolicyContext db, IConfiguration configuration, ILogger<LeavePolicyService> logger)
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

    public override async Task<EntitlementList> GetEntitlements(GetEntitlementsRequest request, ServerCallContext context)
    {
        var list = new EntitlementList();
        list.Entitlements.AddRange(await db.Entitlements.AsNoTracking().OrderBy(e => e.Id)
            .Select(e => new EntitlementModel { LeaveType = e.LeaveType, DaysPerYear = e.DaysPerYear })
            .ToListAsync(context.CancellationToken));
        return list;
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

    public override async Task<WorkCalendar> GetWorkCalendar(GetWorkCalendarRequest request, ServerCallContext context)
    {
        var from = new DateOnly(request.Year, 1, 1);
        var to = new DateOnly(request.Year, 12, 31);

        var calendar = new WorkCalendar { Year = request.Year };
        calendar.WeekendDays.AddRange(WeekendDays().Select(d => (int)d));
        calendar.Holidays.AddRange((await db.PublicHolidays.AsNoTracking()
                .Where(h => h.Date >= from && h.Date <= to)
                .OrderBy(h => h.Date)
                .ToListAsync(context.CancellationToken))
            .Select(ToModel));
        return calendar;
    }

    public override async Task<PublicHolidayModel> AddPublicHoliday(AddPublicHolidayRequest request, ServerCallContext context)
    {
        var date = ParseDate(request.Date);
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Length > 100)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "The holiday name is required (100 characters max)."));

        if (await db.PublicHolidays.AnyAsync(h => h.Date == date, context.CancellationToken))
            throw new RpcException(new Status(StatusCode.AlreadyExists, $"{request.Date} is already a holiday."));

        var holiday = new PublicHoliday { Date = date, Name = request.Name.Trim() };
        db.PublicHolidays.Add(holiday);
        await db.SaveChangesAsync(context.CancellationToken);
        return ToModel(holiday);
    }

    public override async Task<PublicHolidayModel> RemovePublicHoliday(RemovePublicHolidayRequest request, ServerCallContext context)
    {
        var date = ParseDate(request.Date);
        var holiday = await db.PublicHolidays.FirstOrDefaultAsync(h => h.Date == date, context.CancellationToken)
            ?? throw new RpcException(new Status(StatusCode.NotFound, $"{request.Date} is not a holiday."));

        db.PublicHolidays.Remove(holiday);
        await db.SaveChangesAsync(context.CancellationToken);
        return ToModel(holiday);
    }

    // Weekend days come from configuration ("LeavePolicy:WeekendDays"). Default: Friday + Saturday.
    private DayOfWeek[] WeekendDays()
    {
        var configured = configuration.GetSection("LeavePolicy:WeekendDays").Get<DayOfWeek[]>();
        return configured is { Length: > 0 } ? configured : [DayOfWeek.Friday, DayOfWeek.Saturday];
    }

    private static PublicHolidayModel ToModel(PublicHoliday h) =>
        new() { Date = h.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), Name = h.Name };

    private static DateOnly ParseDate(string value) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : throw new RpcException(new Status(StatusCode.InvalidArgument, "Date must look like 2027-05-25."));
}
