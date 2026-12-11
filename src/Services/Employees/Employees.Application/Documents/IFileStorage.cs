namespace Employees.Application.Documents;

// WHERE files live is an Infrastructure detail. Today: a folder on disk (a Docker volume).
// Tomorrow: Azure Blob Storage or Amazon S3 -> only a new class implementing this, nothing else changes.
public interface IFileStorage
{
    Task SaveAsync(string key, Stream content, CancellationToken cancellationToken);
    Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken);
    Task DeleteAsync(string key, CancellationToken cancellationToken);
}
