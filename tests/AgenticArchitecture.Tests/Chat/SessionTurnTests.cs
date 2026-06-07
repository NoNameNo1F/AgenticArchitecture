using AgentIntelligent.Domain.Aggregates;
using AgentIntelligent.Domain.Exceptions;
using FluentAssertions;

namespace AgenticArchitecture.Tests.Chat;

/// <summary>
/// Tests for <see cref="SessionTurn"/> domain invariants.
/// </summary>
public class SessionTurnTests
{
    private static readonly Guid SessionId = Guid.NewGuid();

    // ── Create: valid roles ───────────────────────────────────────────────────

    [Theory]
    [InlineData("user")]
    [InlineData("assistant")]
    public void Create_ValidRole_CreatesSuccessfully(string role)
    {
        var turn = SessionTurn.Create(SessionId, role, "content");
        turn.Role.Should().Be(role);
        turn.SessionId.Should().Be(SessionId);
        turn.Content.Should().Be("content");
        turn.Id.Should().NotBe(Guid.Empty);
        turn.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(2));
    }

    // ── Create: invalid role throws ───────────────────────────────────────────

    [Theory]
    [InlineData("system")]
    [InlineData("admin")]
    [InlineData("")]
    [InlineData("USER")]    // case-sensitive
    public void Create_InvalidRole_ThrowsDomainException(string role)
    {
        var act = () => SessionTurn.Create(SessionId, role, "content");
        act.Should().Throw<DomainException>().WithMessage("*user*assistant*");
    }

    // ── Create: optional chosenPattern ───────────────────────────────────────

    [Fact]
    public void Create_WithChosenPattern_StoresPattern()
    {
        var turn = SessionTurn.Create(SessionId, "assistant", "answer", chosenPattern: "ReAct");
        turn.ChosenPattern.Should().Be("ReAct");
    }

    [Fact]
    public void Create_WithoutChosenPattern_ChosenPatternIsNull()
    {
        var turn = SessionTurn.Create(SessionId, "user", "question");
        turn.ChosenPattern.Should().BeNull();
    }

    // ── Create: attachment paths ──────────────────────────────────────────────

    [Fact]
    public void Create_WithAttachmentPaths_StoresAll()
    {
        var paths = new[] { "/tmp/session-1/a.txt", "/tmp/session-1/b.pdf" };
        var turn  = SessionTurn.Create(SessionId, "user", "text", attachmentPaths: paths);
        turn.AttachmentPaths.Should().BeEquivalentTo(paths);
    }

    [Fact]
    public void Create_NoAttachmentPaths_ReturnsEmptyList()
    {
        var turn = SessionTurn.Create(SessionId, "user", "text");
        turn.AttachmentPaths.Should().BeEmpty();
    }

    // ── SetChosenPattern ──────────────────────────────────────────────────────

    [Fact]
    public void SetChosenPattern_ValidPattern_UpdatesPattern()
    {
        var turn = SessionTurn.Create(SessionId, "assistant", "answer");
        turn.SetChosenPattern("Reflection");
        turn.ChosenPattern.Should().Be("Reflection");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void SetChosenPattern_EmptyOrWhitespace_ThrowsDomainException(string pattern)
    {
        var turn = SessionTurn.Create(SessionId, "assistant", "answer");
        var act  = () => turn.SetChosenPattern(pattern);
        act.Should().Throw<DomainException>().WithMessage("*Pattern*empty*");
    }
}
