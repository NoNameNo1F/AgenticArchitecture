using AgentIntelligent.Domain.Exceptions;

namespace AgentIntelligent.Domain.Aggregates;

public enum Effort { Low, Balanced, High }

/// <summary>
/// Aggregate root for a unified chat session. Tracks configuration (provider, model, effort,
/// enabled tools) and its closed state. Turns and activity events are child entities.
/// </summary>
public sealed class ChatSession
{
    private readonly List<string> _enabledTools = [];

    public Guid Id { get; private set; }
    public string UserId { get; private set; } = "";
    public IReadOnlyList<string> EnabledTools => _enabledTools.AsReadOnly();
    public Guid? ProviderId { get; private set; }
    public string? ModelName { get; private set; }
    public Effort Effort { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? ClosedAt { get; private set; }

    private ChatSession() { }

    // ── Factory ──────────────────────────────────────────────────────────────

    public static ChatSession Create(
        string userId,
        IEnumerable<string>? enabledTools = null,
        Guid? providerId = null,
        string? modelName = null,
        Effort effort = Effort.Balanced)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new DomainException("UserId cannot be empty.");

        var session = new ChatSession
        {
            Id         = Guid.NewGuid(),
            UserId     = userId,
            ProviderId = providerId,
            ModelName  = modelName?.Trim(),
            Effort     = effort,
            CreatedAt  = DateTime.UtcNow
        };

        if (enabledTools is not null)
            session._enabledTools.AddRange(enabledTools);

        return session;
    }

    // ── Mutations ─────────────────────────────────────────────────────────────

    public void UpdateConfig(Guid? providerId, string? modelName, Effort? effort)
    {
        EnsureOpen();
        if (providerId.HasValue) ProviderId = providerId;
        if (modelName is not null) ModelName = modelName.Trim();
        if (effort.HasValue) Effort = effort.Value;
    }

    public void SetEnabledTools(IEnumerable<string> tools)
    {
        EnsureOpen();
        _enabledTools.Clear();
        _enabledTools.AddRange(tools);
    }

    public void Close()
    {
        EnsureOpen();
        ClosedAt = DateTime.UtcNow;
    }

    public bool IsOwnedBy(string userId) => UserId == userId;

    private void EnsureOpen()
    {
        if (ClosedAt.HasValue)
            throw new DomainException("Cannot mutate a closed chat session.");
    }
}
