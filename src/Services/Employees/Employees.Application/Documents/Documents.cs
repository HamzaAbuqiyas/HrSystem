using Employees.Application.Common;
using Employees.Application.Data;
using Employees.Domain.Entities;
using Employees.Domain.ValueObjects;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Documents;

public record DocumentCaller(Guid? EmployeeId, string Email, bool IsAdmin)
{
    // Admin: all files. An employee: only their own files.
    public bool CanAccess(Guid employeeId) => IsAdmin || EmployeeId == employeeId;
}

public record DocumentDto(Guid Id, Guid EmployeeId, string Category, string FileName, string ContentType, long SizeBytes,
    string UploadedBy, DateTime UploadedAtUtc);

public record DocumentFile(Stream Content, string ContentType, string FileName);

public static class DocumentCategories { public const string Kind = "DocumentCategory"; }

// ---------- Upload ----------
public record UploadDocumentCommand(DocumentCaller Caller, Guid EmployeeId, string Category, string FileName, long Length,
    Stream Content) : IRequest<OperationResult<DocumentDto>>;

public class UploadDocumentCommandHandler(IApplicationDbContext db, IFileStorage storage, TimeProvider clock)
    : IRequestHandler<UploadDocumentCommand, OperationResult<DocumentDto>>
{
    public async Task<OperationResult<DocumentDto>> Handle(UploadDocumentCommand request, CancellationToken ct)
    {
        if (!request.Caller.CanAccess(request.EmployeeId))
            return OperationResult<DocumentDto>.Forbidden("You can only upload your own documents.");

        var employeeId = new EmployeeId(request.EmployeeId);
        if (!await db.Employees.AnyAsync(e => e.Id == employeeId, ct))
            return OperationResult<DocumentDto>.NotFound("Employee not found.");

        // Document categories are data (admin Settings), not an enum.
        if (!await db.Lookups.AnyAsync(l => l.Kind == DocumentCategories.Kind && l.Name == request.Category && l.IsActive, ct))
            return OperationResult<DocumentDto>.Invalid($"'{request.Category}' is not a document category.");

        if (request.Length is 0 or > FileSignature.MaxSizeBytes)
            return OperationResult<DocumentDto>.Invalid("The file must be between 1 byte and 5 MB.");

        // Read the first bytes to check what the file REALLY is, then go back to the start.
        using var buffer = new MemoryStream();
        await request.Content.CopyToAsync(buffer, ct);
        if (buffer.Length > FileSignature.MaxSizeBytes)
            return OperationResult<DocumentDto>.Invalid("The file must be at most 5 MB.");

        var contentType = FileSignature.Detect(request.FileName, buffer.GetBuffer().AsSpan(0, (int)Math.Min(16, buffer.Length)));
        if (contentType is null)
            return OperationResult<DocumentDto>.Invalid($"Only real {FileSignature.AllowedExtensions} files are accepted.");

        // 1. save the file under OUR name   2. save the metadata. If step 2 fails, remove the file (no orphans).
        var key = $"{request.EmployeeId:N}/{Guid.NewGuid():N}";
        buffer.Position = 0;
        await storage.SaveAsync(key, buffer, ct);

        var document = EmployeeDocument.Create(employeeId, request.Category, FileSignature.SafeFileName(request.FileName), contentType,
            buffer.Length, key, request.Caller.Email, clock.GetUtcNow().UtcDateTime);
        try
        {
            db.EmployeeDocuments.Add(document);
            await db.SaveChangesAsync(ct);
        }
        catch
        {
            await storage.DeleteAsync(key, CancellationToken.None);
            throw;
        }

        return OperationResult<DocumentDto>.Success(DocumentMapping.ToDto(document));
    }
}

// ---------- List ----------
public record GetDocumentsQuery(DocumentCaller Caller, Guid EmployeeId) : IRequest<OperationResult<List<DocumentDto>>>;

public class GetDocumentsQueryHandler(IApplicationDbContext db) : IRequestHandler<GetDocumentsQuery, OperationResult<List<DocumentDto>>>
{
    public async Task<OperationResult<List<DocumentDto>>> Handle(GetDocumentsQuery request, CancellationToken ct)
    {
        if (!request.Caller.CanAccess(request.EmployeeId))
            return OperationResult<List<DocumentDto>>.Forbidden("You can only see your own documents.");

        var employeeId = new EmployeeId(request.EmployeeId);
        var documents = await db.EmployeeDocuments.AsNoTracking().Where(d => d.EmployeeId == employeeId)
            .OrderByDescending(d => d.UploadedAtUtc).ToListAsync(ct);
        return OperationResult<List<DocumentDto>>.Success(documents.Select(DocumentMapping.ToDto).ToList());
    }
}

// ---------- Download ----------
public record DownloadDocumentQuery(DocumentCaller Caller, Guid EmployeeId, Guid DocumentId) : IRequest<OperationResult<DocumentFile>>;

public class DownloadDocumentQueryHandler(IApplicationDbContext db, IFileStorage storage)
    : IRequestHandler<DownloadDocumentQuery, OperationResult<DocumentFile>>
{
    public async Task<OperationResult<DocumentFile>> Handle(DownloadDocumentQuery request, CancellationToken ct)
    {
        if (!request.Caller.CanAccess(request.EmployeeId))
            return OperationResult<DocumentFile>.Forbidden("You can only download your own documents.");

        var employeeId = new EmployeeId(request.EmployeeId);
        var document = await db.EmployeeDocuments.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == request.DocumentId && d.EmployeeId == employeeId, ct); // id AND owner must match
        var stream = document is null ? null : await storage.OpenReadAsync(document.StorageKey, ct);

        return stream is null
            ? OperationResult<DocumentFile>.NotFound("Document not found.")
            : OperationResult<DocumentFile>.Success(new DocumentFile(stream, document!.ContentType, document.FileName));
    }
}

// ---------- Delete (Admin) ----------
public record DeleteDocumentCommand(DocumentCaller Caller, Guid EmployeeId, Guid DocumentId) : IRequest<OperationResult>;

public class DeleteDocumentCommandHandler(IApplicationDbContext db, IFileStorage storage) : IRequestHandler<DeleteDocumentCommand, OperationResult>
{
    public async Task<OperationResult> Handle(DeleteDocumentCommand request, CancellationToken ct)
    {
        if (!request.Caller.IsAdmin)
            return OperationResult.Forbidden("Only HR (admin) can delete documents.");

        var employeeId = new EmployeeId(request.EmployeeId);
        var document = await db.EmployeeDocuments.FirstOrDefaultAsync(d => d.Id == request.DocumentId && d.EmployeeId == employeeId, ct);
        if (document is null)
            return OperationResult.NotFound("Document not found.");

        db.EmployeeDocuments.Remove(document);
        await db.SaveChangesAsync(ct);
        await storage.DeleteAsync(document.StorageKey, ct); // after the DB: a leftover file is harmless, a missing one is not
        return OperationResult.Success();
    }
}

public static class DocumentMapping
{
    public static DocumentDto ToDto(EmployeeDocument d) => new(d.Id, d.EmployeeId.Value, d.Category, d.FileName,
        d.ContentType, d.SizeBytes, d.UploadedBy, d.UploadedAtUtc);
}
