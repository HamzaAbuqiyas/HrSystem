using Employees.Domain.ValueObjects;

namespace Employees.Domain.Entities;

public enum DocumentCategory { Contract, IdDocument, Certificate, Other }

// Information ABOUT a file (who, what, how big). The file itself is in the file storage, not in SQL.
// A simple entity (no rules worth an aggregate): it's created and deleted, never changed.
public class EmployeeDocument
{
    public Guid Id { get; private set; }
    public EmployeeId EmployeeId { get; private set; }
    public DocumentCategory Category { get; private set; }
    public string FileName { get; private set; } = string.Empty;    // the user's name, only for display + download
    public string ContentType { get; private set; } = string.Empty;
    public long SizeBytes { get; private set; }
    public string StorageKey { get; private set; } = string.Empty;  // OUR name on disk (a Guid): never the user's name
    public string UploadedBy { get; private set; } = string.Empty;
    public DateTime UploadedAtUtc { get; private set; }

    private EmployeeDocument() { }

    public static EmployeeDocument Create(EmployeeId employeeId, DocumentCategory category, string fileName, string contentType,
        long sizeBytes, string storageKey, string uploadedBy, DateTime nowUtc) => new()
    {
        Id = Guid.NewGuid(), EmployeeId = employeeId, Category = category, FileName = fileName, ContentType = contentType,
        SizeBytes = sizeBytes, StorageKey = storageKey, UploadedBy = uploadedBy, UploadedAtUtc = nowUtc
    };
}
