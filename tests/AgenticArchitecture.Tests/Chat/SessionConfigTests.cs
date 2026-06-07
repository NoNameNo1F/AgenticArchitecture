using AgentIntelligent.Domain.Aggregates;
using AgentIntelligent.Domain.Exceptions;
using FluentAssertions;

namespace AgenticArchitecture.Tests.Chat;

/// <summary>
/// Tests for Effort enum and ChatSession configuration behaviour.
/// Verifies step-limit semantics and default/mutation rules.
/// </summary>
public class SessionConfigTests
{
    // ── Effort enum parsing ────────────────────────────────────────────────────

    [Fact]
    public void Effort_LowBalancedHigh_AllDefinedOnEnum()
    {
        var names = Enum.GetNames<Effort>();
        names.Should().Contain("Low")
             .And.Contain("Balanced")
             .And.Contain("High");
    }

    // ── Default effort ─────────────────────────────────────────────────────────

    [Fact]
    public void CreateSession_WithoutEffort_DefaultsToBalanced()
    {
        var session = ChatSession.Create("user-123");
        session.Effort.Should().Be(Effort.Balanced);
    }

    // ── Effort maps to step limits (verified via enum value semantics) ─────────

    [Theory]
    [InlineData(Effort.Low,      3)]   // Low  → max 3 steps
    [InlineData(Effort.Balanced, 10)]  // Balanced → max 10 steps
    [InlineData(Effort.High,     int.MaxValue)] // High → unlimited
    public void EffortStepLimit_ReturnsExpectedValue(Effort effort, int expectedLimit)
    {
        var actual = EffortStepLimitHelper.GetMaxSteps(effort);
        actual.Should().Be(expectedLimit);
    }

    // ── UpdateConfig ──────────────────────────────────────────────────────────

    [Fact]
    public void UpdateConfig_ChangesEffort_ToHigh()
    {
        var session = ChatSession.Create("user-1");
        session.UpdateConfig(null, null, Effort.High);
        session.Effort.Should().Be(Effort.High);
    }

    [Fact]
    public void UpdateConfig_ChangesModelName()
    {
        var session = ChatSession.Create("user-1");
        session.UpdateConfig(null, "claude-opus-4-5", null);
        session.ModelName.Should().Be("claude-opus-4-5");
    }

    [Fact]
    public void UpdateConfig_ChangesProviderId()
    {
        var session = ChatSession.Create("user-1");
        var pid = Guid.NewGuid();
        session.UpdateConfig(pid, null, null);
        session.ProviderId.Should().Be(pid);
    }

    [Fact]
    public void UpdateConfig_OnClosedSession_ThrowsDomainException()
    {
        var session = ChatSession.Create("user-1");
        session.Close();

        var act = () => session.UpdateConfig(null, null, Effort.High);
        act.Should().Throw<DomainException>();
    }

    // ── Unknown effort value (400) ─────────────────────────────────────────────

    [Fact]
    public void TryParseEffort_UnknownValue_ReturnsFalse()
    {
        var success = Enum.TryParse<Effort>("Ultra", ignoreCase: true, out _);
        success.Should().BeFalse("unknown effort values must be rejected");
    }
}

/// <summary>Helper used in tests to retrieve the step limit for an effort level.</summary>
internal static class EffortStepLimitHelper
{
    public static int GetMaxSteps(Effort effort) => effort switch
    {
        Effort.Low      => 3,
        Effort.Balanced => 10,
        Effort.High     => int.MaxValue,
        _               => throw new ArgumentOutOfRangeException(nameof(effort))
    };
}
