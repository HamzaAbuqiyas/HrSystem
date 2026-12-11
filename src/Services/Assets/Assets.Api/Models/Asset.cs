namespace Assets.Api.Models;

public enum AssetStatus { Available, Assigned, InRepair, Retired }

// A piece of company equipment. Its tag (e.g. LAP-0007) is written on a sticker on the device.
public class Asset
{
    public Guid Id { get; set; }
    public string Tag { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;   // a name from the "AssetType" list (admin-managed data)
    public string Model { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public DateOnly? PurchaseDate { get; set; }
    public decimal? PurchaseCost { get; set; }
    public AssetStatus Status { get; set; } = AssetStatus.Available;
    public Guid? AssignedToEmployeeId { get; set; }
    public string? AssignedToName { get; set; }
    public DateTime? AssignedAtUtc { get; set; }
    public List<AssetAssignment> History { get; set; } = [];
}

// Who had it, from when to when: the full history, never overwritten.
public class AssetAssignment
{
    public Guid Id { get; set; }
    public Guid AssetId { get; set; }
    public Guid EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public DateTime AssignedAtUtc { get; set; }
    public DateTime? ReturnedAtUtc { get; set; }
    public string? ReturnNote { get; set; }
}
