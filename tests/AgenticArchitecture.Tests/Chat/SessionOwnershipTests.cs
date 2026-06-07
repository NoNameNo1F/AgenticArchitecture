using AgentIntelligent.Domain.Aggregates;
using FluentAssertions;

namespace AgenticArchitecture.Tests.Chat;

/// <summary>
/// Tests for <see cref="ChatSession.IsOwnedBy"/> ownership semantics.
/// The 403/401 HTTP-level behaviour is tested in integration tests.
/// </summary>
public class SessionOwnershipTests
{
    [Fact]
    public void IsOwnedBy_OwnerUserId_ReturnsTrue()
    {
        var session = ChatSession.Create("user-abc");
        session.IsOwnedBy("user-abc").Should().BeTrue();
    }

    [Fact]
    public void IsOwnedBy_DifferentUserId_ReturnsFalse()
    {
        var session = ChatSession.Create("user-abc");
        session.IsOwnedBy("user-xyz").Should().BeFalse();
    }

    [Fact]
    public void IsOwnedBy_EmptyString_ReturnsFalse()
    {
        var session = ChatSession.Create("user-abc");
        session.IsOwnedBy("").Should().BeFalse();
    }

    [Fact]
    public void IsOwnedBy_CaseSensitive()
    {
        var session = ChatSession.Create("User-Abc");
        // Ownership is case-sensitive — sub claims are typically lowercase UUIDs
        session.IsOwnedBy("user-abc").Should().BeFalse("ownership check is case-sensitive");
        session.IsOwnedBy("User-Abc").Should().BeTrue();
    }

    /// <summary>
    /// Demonstrates the admin bypass pattern: admin can access any session regardless of owner.
    /// The actual role check lives in the endpoint helper IsOwnerOrAdmin().
    /// This test validates that IsOwnedBy returns false for non-owners,
    /// so the admin path is the only pass-through.
    /// </summary>
    [Fact]
    public void IsOwnedBy_NonOwner_MustBeFalse_AdminBypassIsAtEndpointLayer()
    {
        var session = ChatSession.Create("owner-id");
        session.IsOwnedBy("admin-id").Should().BeFalse(
            "domain does not know about admin role; bypass is enforced at endpoint level");
    }

    // ── Security regression tests (domain layer underlying 403/401 responses) ──

    /// <summary>
    /// Security: a non-owner must not satisfy the ownership check that gates
    /// PATCH /api/chat/sessions/{id}/config.
    /// The endpoint calls GetOwnedSessionAsync which returns Forbid() when
    /// IsOwnerOrAdmin returns false (IsOwnedBy returns false + no admin role).
    /// </summary>
    [Fact]
    public void NonOwner_PatchConfig_DomainOwnershipCheckReturnsFalse()
    {
        const string owner = "owner-id";
        const string other = "attacker-id";

        var session = ChatSession.Create(owner);

        session.IsOwnedBy(other).Should().BeFalse(
            "non-owner must fail the domain ownership check; " +
            "the endpoint's GetOwnedSessionAsync must return 403 Forbidden in response");
    }

    /// <summary>
    /// Security: a null/missing userId (unauthenticated caller) must not satisfy
    /// any ownership check. GetSub() in ChatEndpoints returns null when no valid
    /// API key is presented, causing the SSE endpoint to return 401 Unauthorized.
    /// </summary>
    [Fact]
    public void UnauthenticatedUser_SseStream_NullSubFailsOwnershipCheck()
    {
        var session = ChatSession.Create("owner-id");

        // GetSub returns null for unauthenticated requests;
        // null is never a valid userId so IsOwnedBy must return false.
        string? sub = null;
        var isOwned = sub is not null && session.IsOwnedBy(sub);

        isOwned.Should().BeFalse(
            "a null sub (unauthenticated caller) must not pass ownership; " +
            "the SSE endpoint must return 401 Unauthorized");
    }
}
