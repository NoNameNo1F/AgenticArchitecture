using AgentIntelligent.Application.Chat;

namespace AgentIntelligent.Infrastructure.Chat;

/// <summary>
/// Stores uploaded session files under <c>/tmp/session-{sessionId}/</c>.
/// Implements <see cref="IFileStorage"/> to keep System.IO out of the Application layer.
/// </summary>
public sealed class FileStorage : IFileStorage
{
    private const int MaxTextChars = 32_000;

    public async Task<(string Path, string? TextContent)> SaveFileAsync(
        Guid sessionId,
        string fileName,
        string mimeType,
        Stream content,
        CancellationToken ct = default)
    {
        var dir = SessionDir(sessionId);
        Directory.CreateDirectory(dir);

        // Sanitise filename — strip directory traversal components
        var safeName = System.IO.Path.GetFileName(fileName);
        if (string.IsNullOrWhiteSpace(safeName)) safeName = Guid.NewGuid().ToString();

        var dest = System.IO.Path.Combine(dir, safeName);
        await using var fs = File.Create(dest);
        await content.CopyToAsync(fs, ct);

        string? textContent = null;
        if (!mimeType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            fs.Seek(0, SeekOrigin.Begin);
            using var reader = new StreamReader(fs, leaveOpen: true);
            var raw = await reader.ReadToEndAsync(ct);
            textContent = raw.Length > MaxTextChars ? raw[..MaxTextChars] : raw;
        }

        return (dest, textContent);
    }

    public Task DeleteSessionDirectoryAsync(Guid sessionId, CancellationToken ct = default)
    {
        var dir = SessionDir(sessionId);
        if (Directory.Exists(dir))
            Directory.Delete(dir, recursive: true);
        return Task.CompletedTask;
    }

    private static string SessionDir(Guid sessionId) =>
        System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"session-{sessionId}");
}
