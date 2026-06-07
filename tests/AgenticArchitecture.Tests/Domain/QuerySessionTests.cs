using AgentIntelligent.Domain.Aggregates;
using AgentIntelligent.Domain.Exceptions;
using FluentAssertions;

namespace AgenticArchitecture.Tests.Domain;

/// <summary>
/// Tests for the QuerySession aggregate state machine.
/// Each test covers one transition or one invalid transition.
/// </summary>
public class QuerySessionTests
{
    // ── Create ─────────────────────────────────────────────────────────────

    [Fact]
    public void Create_SetsStatusPending_AndSeedsFirstUserTurn()
    {
        var session = QuerySession.Create("hello");

        session.Status.Should().Be(QuerySessionStatus.Pending);
        session.Query.Value.Should().Be("hello");
        session.Turns.Should().HaveCount(1);
        session.Turns[0].Role.Should().Be("user");
        session.Turns[0].Content.Should().Be("hello");
    }

    [Fact]
    public void Create_RaisesQueryReceivedEvent()
    {
        var session = QuerySession.Create("hello");
        session.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "QueryReceivedEvent");
    }

    // ── StartProcessing ────────────────────────────────────────────────────

    [Fact]
    public void StartProcessing_FromPending_SetsStatusProcessing()
    {
        var session = QuerySession.Create("q");
        session.StartProcessing();
        session.Status.Should().Be(QuerySessionStatus.Processing);
    }

    [Fact]
    public void StartProcessing_WhenNotPending_ThrowsDomainException()
    {
        var session = QuerySession.Create("q");
        session.StartProcessing();

        var act = () => session.StartProcessing();
        act.Should().Throw<DomainException>();
    }

    // ── SelectPattern ──────────────────────────────────────────────────────

    [Fact]
    public void SelectPattern_WhileProcessing_SetsPattern()
    {
        var session = QuerySession.Create("q");
        session.StartProcessing();
        session.SelectPattern("ChainOfThought", "keyword match");

        session.SelectedPattern.Should().Be("ChainOfThought");
        session.SelectionReason.Should().Be("keyword match");
    }

    [Fact]
    public void SelectPattern_WhenNotProcessing_ThrowsDomainException()
    {
        var session = QuerySession.Create("q");
        var act = () => session.SelectPattern("ChainOfThought", "reason");
        act.Should().Throw<DomainException>();
    }

    // ── Complete ───────────────────────────────────────────────────────────

    [Fact]
    public void Complete_FromProcessing_SetsCompletedAndAppendsAssistantTurn()
    {
        var session = QuerySession.Create("q");
        session.StartProcessing();
        session.Complete("the answer");

        session.Status.Should().Be(QuerySessionStatus.Completed);
        session.FinalAnswer.Should().Be("the answer");
        session.CompletedAt.Should().NotBeNull();
        session.Turns.Should().HaveCount(2);
        session.Turns[1].Role.Should().Be("assistant");
        session.Turns[1].Content.Should().Be("the answer");
    }

    [Fact]
    public void Complete_WhenNotProcessing_ThrowsDomainException()
    {
        var session = QuerySession.Create("q");
        var act = () => session.Complete("answer");
        act.Should().Throw<DomainException>();
    }

    // ── Fail ───────────────────────────────────────────────────────────────

    [Fact]
    public void Fail_SetsStatusFailed_AndDoesNotAppendTurn()
    {
        var session = QuerySession.Create("q");
        session.StartProcessing();
        session.Fail("network error");

        session.Status.Should().Be(QuerySessionStatus.Failed);
        session.ErrorMessage.Should().Be("network error");
        session.Turns.Should().HaveCount(1, "failed sessions don't append an assistant turn");
    }

    [Fact]
    public void Fail_WhenAlreadyCompleted_ThrowsDomainException()
    {
        var session = QuerySession.Create("q");
        session.StartProcessing();
        session.Complete("ok");

        var act = () => session.Fail("too late");
        act.Should().Throw<DomainException>();
    }

    // ── AddUserTurn (multi-turn) ───────────────────────────────────────────

    [Fact]
    public void AddUserTurn_FromCompleted_ResetsToPendingAndAppendsUserTurn()
    {
        var session = QuerySession.Create("first");
        session.StartProcessing();
        session.Complete("first answer");

        session.AddUserTurn("follow-up");

        session.Status.Should().Be(QuerySessionStatus.Pending);
        session.Turns.Should().HaveCount(3);
        session.Turns[2].Role.Should().Be("user");
        session.Turns[2].Content.Should().Be("follow-up");
    }

    [Fact]
    public void AddUserTurn_FromFailed_ThrowsDomainException()
    {
        var session = QuerySession.Create("q");
        session.StartProcessing();
        session.Fail("error");

        var act = () => session.AddUserTurn("retry");
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void AddUserTurn_UpdatesQueryToLatestMessage()
    {
        var session = QuerySession.Create("first");
        session.StartProcessing();
        session.Complete("answer");
        session.AddUserTurn("second question");

        session.Query.Value.Should().Be("second question");
    }
}
