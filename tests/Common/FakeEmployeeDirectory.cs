using System.Collections.Concurrent;
using BuildingBlocks.Http;

namespace HrSystem.Tests.Common;

// Replaces the HTTP call to Employees: ONE test manager, whose team a test fills with InTeam(employeeId).
public class FakeEmployeeDirectory : IEmployeeDirectory
{
    public static readonly Guid ManagerId = Guid.Parse("00000000-0000-0000-0000-00000000a001");
    private static readonly ConcurrentDictionary<Guid, byte> Members = new();

    public static Guid InTeam(Guid employeeId) { Members[employeeId] = 0; return employeeId; }

    public Task<IReadOnlySet<Guid>> GetDirectReportsAsync(Guid managerEmployeeId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlySet<Guid>>(managerEmployeeId == ManagerId ? Members.Keys.ToHashSet() : new HashSet<Guid>());
}
