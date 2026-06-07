namespace AgentIntelligent.Application.Chat;

/// <summary>
/// Abstracts session-scoped file persistence so the Application layer
/// has no direct dependency on System.IO.
/// </summary>
public interface IFileStorage
{
    /// <summary>
    /// Saves a file to the session-scoped storage area.
    /// Returns the stored path and, for non-image files, the text content
    /// (truncated to ~32 000 characters for LLM context).
    /// </summary>
    Task<(string Path, string? TextContent)> SaveFileAsync(
        Guid sessionId,
        string fileName,
        string mimeType,
        Stream content,
        CancellationToken ct = default);

    /// <summary>Deletes all files stored for a session.</summary>
    Task DeleteSessionDirectoryAsync(Guid sessionId, CancellationToken ct = default);
}
