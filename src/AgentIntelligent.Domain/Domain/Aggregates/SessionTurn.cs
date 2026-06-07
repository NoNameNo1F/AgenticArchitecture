using AgentIntelligent.Domain.Exceptions;

namespace AgentIntelligent.Domain.Aggregates;

/// <summary>
/// Represents a single turn in a chat session (role = user | assistant).
/// Tracks the chosen reasoning pattern and any file attachment paths.
/// </summary>
public sealed class SessionTurn
{
    private readonly List<string> _attachmentPaths = [];

    public Guid Id { get; private set; }
    public Guid SessionId { get; private set; }
    public string Role { get; private set; } = "";
    public string Content { get; private set; } = "";
    public string? ChosenPattern { get; private set; }
    public IReadOnlyList<string> AttachmentPaths => _attachmentPaths.AsReadOnly();
    public DateTime CreatedAt { get; private set; }

    private SessionTurn() { }

    public static SessionTurn Create(
        Guid sessionId,
        string role,
        string content,
        string? chosenPattern = null,
        IEnumerable<string>? attachmentPaths = null)
    {
        if (role is not ("user" or "assistant"))
            throw new DomainException($"Role must be 'user' or 'assistant'. Got: '{role}'");

        var turn = new SessionTurn
        {
            Id             = Guid.NewGuid(),
            SessionId      = sessionId,
            Role           = role,
            Content        = content,
            ChosenPattern  = chosenPattern,
            CreatedAt      = DateTime.UtcNow
        };

        if (attachmentPaths is not null)
            turn._attachmentPaths.AddRange(attachmentPaths);

        return turn;
    }

    public void SetChosenPattern(string pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern))
            throw new DomainException("Pattern cannot be empty.");
        ChosenPattern = pattern;
    }
}
