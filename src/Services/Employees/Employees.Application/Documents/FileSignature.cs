namespace Employees.Application.Documents;

// NEVER trust the file name or the Content-Type sent by the browser: both are written by the client.
// Real check: the first bytes of the file ("magic numbers") tell what the file really is.
public static class FileSignature
{
    public const long MaxSizeBytes = 5 * 1024 * 1024; // 5 MB

    private static readonly (string Extension, string ContentType, byte[] Magic)[] Allowed =
    [
        (".pdf", "application/pdf", "%PDF"u8.ToArray()),
        (".png", "image/png", [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]),
        (".jpg", "image/jpeg", [0xFF, 0xD8, 0xFF]),
        (".jpeg", "image/jpeg", [0xFF, 0xD8, 0xFF]),
    ];

    public static string AllowedExtensions => string.Join(", ", Allowed.Select(a => a.Extension).Distinct());

    // Returns the REAL content type, or null when the extension or the bytes don't match an allowed type.
    public static string? Detect(string fileName, ReadOnlySpan<byte> firstBytes)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        foreach (var (ext, contentType, magic) in Allowed)
            if (ext == extension && firstBytes.StartsWith(magic))
                return contentType;
        return null;
    }

    // "../../etc/passwd" -> "passwd", weird characters removed, length limited. Only used for display.
    public static string SafeFileName(string fileName)
    {
        var name = Path.GetFileName(fileName.Replace('\\', '/'));
        name = new string(name.Where(c => !char.IsControl(c) && !Path.GetInvalidFileNameChars().Contains(c) && c != '"').ToArray());
        return name.Length switch { 0 => "file", > 150 => name[^150..], _ => name };
    }
}
