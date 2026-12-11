using System.Globalization;
using Grpc.Core;
using LeavePolicy.Grpc.Data;
using LeavePolicy.Grpc.Models;
using Microsoft.EntityFrameworkCore;

namespace LeavePolicy.Grpc.Services;

// LeavePolicyProtoServiceBase is GENERATED from the .proto file.
// We only override the methods and write the logic. Every rule here is read from the DATABASE
// (leave types, weekend days, holidays): an admin changes them in the app, no deployment needed.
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
        return ToModel(entitlement);
    }

    public override async Task<EntitlementList> GetEntitlements(GetEntitlementsRequest request, ServerCallContext context)
    {
        var query = db.Entitlements.AsNoTracking();
        if (!request.IncludeInactive) query = query.Where(e => e.IsActive);

        var list = new EntitlementList();
        list.Entitlements.AddRange((await query.OrderBy(e => e.SortOrder).ThenBy(e => e.Id).ToListAsync(context.CancellationToken)).Select(ToModel));
        return list;
    }

    public override async Task<EntitlementModel> UpdateEntitlement(UpdateEntitlementRequest request, ServerCallContext context)
    {
        if (request.DaysPerYear is < 0 or > 365)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Days per year must be between 0 and 365."));

        var entitlement = await db.Entitlements
            .FirstOrDefaultAsync(e => e.LeaveType == request.LeaveType, context.CancellationToken)
            ?? throw new RpcException(new Status(StatusCode.NotFound, $"No policy for leave type '{request.LeaveType}'."));

        entitlement.DaysPerYear = request.DaysPerYear;
        entitlement.IsPaid = request.IsPaid;
        entitlement.IsActive = request.IsActive;
        await db.SaveChangesAsync(context.CancellationToken);
        return ToModel(entitlement);
    }

    public override async Task<EntitlementModel> CreateLeaveType(CreateLeaveTypeRequest request, ServerCallContext context)
    {
        var name = request.LeaveType?.Trim() ?? "";
        if (name.Length is 0 or > 50 || !name.All(c => char.IsLetterOrDigit(c) || c == ' '))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "A name of letters and digits is required (50 characters max)."));
        if (request.DaysPerYear is < 0 or > 365)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Days per year must be between 0 and 365."));
        if (await db.Entitlements.AnyAsync(e => e.LeaveType.ToLower() == name.ToLower(), context.CancellationToken))
            throw new RpcException(new Status(StatusCode.AlreadyExists, $"The leave type '{name}' already exists."));

        var order = (await db.Entitlements.MaxAsync(e => (int?)e.SortOrder, context.CancellationToken) ?? 0) + 1;
        var entitlement = new Entitlement { LeaveType = name, DaysPerYear = request.DaysPerYear, IsPaid = request.IsPaid, SortOrder = order };
        db.Entitlements.Add(entitlement);
        await db.SaveChangesAsync(context.CancellationToken);
        return ToModel(entitlement);
    }

    public override async Task<WorkCalendar> GetWorkCalendar(GetWorkCalendarRequest request, ServerCallContext context)
    {
        var from = new DateOnly(request.Year, 1, 1);
        var to = new DateOnly(request.Year, 12, 31);

        var calendar = new WorkCalendar { Year = request.Year };
        calendar.WeekendDays.AddRange(await db.WeekendDays.AsNoTracking().OrderBy(w => w.Day).Select(w => (int)w.Day).ToListAsync(context.CancellationToken));
        calendar.Holidays.AddRange((await db.PublicHolidays.AsNoTracking()
                .Where(h => h.Date >= from && h.Date <= to)
                .OrderBy(h => h.Date)
                .ToListAsync(context.CancellationToken))
            .Select(ToModel));
        return calendar;
    }

    public override async Task<WorkCalendar> SetWeekendDays(SetWeekendDaysRequest request, ServerCallContext context)
    {
        var days = request.Days.Distinct().ToList();
        if (days.Any(d => d is < 0 or > 6) || days.Count > 3)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Choose up to 3 weekend days."));

        db.WeekendDays.RemoveRange(db.WeekendDays);
        db.WeekendDays.AddRange(days.Select(d => new WeekendDay { Day = (DayOfWeek)d }));
        await db.SaveChangesAsync(context.CancellationToken);
        return await GetWorkCalendar(new GetWorkCalendarRequest { Year = DateTime.UtcNow.Year }, context);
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

    private static EntitlementModel ToModel(Entitlement e) =>
        new() { LeaveType = e.LeaveType, DaysPerYear = e.DaysPerYear, IsPaid = e.IsPaid, IsActive = e.IsActive };

    private static PublicHolidayModel ToModel(PublicHoliday h) =>
        new() { Date = h.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), Name = h.Name };

    private static DateOnly ParseDate(string value) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : throw new RpcException(new Status(StatusCode.InvalidArgument, "Date must look like 2027-05-25."));
}
