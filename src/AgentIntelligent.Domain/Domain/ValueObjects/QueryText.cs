using AgentIntelligent.Domain.Exceptions;

namespace AgentIntelligent.Domain.ValueObjects;

/// <summary>
/// Value object that encapsulates and validates the raw query string.
/// Immutable by design — equality is structural (record).
/// </summary>
public sealed record QueryText
{
    public const int MaxLength = 2000;

    public string Value { get; }

    public QueryText(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException("Query text cannot be empty.");
        if (value.Length > MaxLength)
            throw new DomainException($"Query text must not exceed {MaxLength} characters.");

        Value = value.Trim();
    }

    public static implicit operator string(QueryText q) => q.Value;
    public override string ToString() => Value;
}
