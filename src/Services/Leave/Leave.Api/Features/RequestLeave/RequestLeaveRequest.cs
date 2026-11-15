using System.ComponentModel.DataAnnotations;
using Leave.Api.Domain;

namespace Leave.Api.Features.RequestLeave;


public record RequestLeaveRequest(
    Guid EmployeeId,
    LeaveType Type,
    [Required, MaxLength(500)] string Reason,
    DateOnly StartDate,
    DateOnly EndDate);
