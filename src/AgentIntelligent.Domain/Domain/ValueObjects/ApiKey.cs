using AgentIntelligent.Domain.Exceptions;

namespace AgentIntelligent.Domain.ValueObjects;

/// <summary>
/// Value object wrapping an LLM provider API key.
/// Masks the key when serialised/logged — only the last 4 chars are visible.
/// </summary>
public sealed record ApiKey
{
    public string Value { get; }

    public ApiKey(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException("API key cannot be empty.");

        Value = value.Trim();
    }

    /// <summary>Returns a masked representation: <c>sk-***...abcd</c>.</summary>
    public string Masked =>
        Value.Length > 8
            ? $"***{Value[^4..]}"
            : "****";

    public override string ToString() => Masked;
}
