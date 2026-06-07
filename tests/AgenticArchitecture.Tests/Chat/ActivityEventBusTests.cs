using AgentIntelligent.Application.Chat;
using AgentIntelligent.Domain.Aggregates;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgenticArchitecture.Tests.Chat;

/// <summary>
/// Tests for <see cref="ActivityEventBus"/> publish/subscribe semantics.
/// </summary>
public class ActivityEventBusTests
{
    private static ActivityEventBus CreateBus() =>
        new(NullLogger<ActivityEventBus>.Instance);

    private static IAgentActivityEvent CreateEvent(Guid sessionId, string type = "activity.step") =>
        new AgentActivityEvent(type, sessionId, 0, "label", null, DateTime.UtcNow);

    // ── Publish → Subscribe delivers event ────────────────────────────────────

    [Fact]
    public async Task PublishThenSubscribe_DeliversEvent()
    {
        var bus       = CreateBus();
        var sessionId = Guid.NewGuid();
        var @event    = CreateEvent(sessionId);

        var reader = bus.Subscribe(sessionId);
        bus.Publish(sessionId, @event);

        var received = await reader.ReadAsync();
        received.Should().Be(@event);
    }

    [Fact]
    public async Task Publish_BeforeSubscribe_StillDeliversEvent()
    {
        // Publish creates the channel on first call
        var bus       = CreateBus();
        var sessionId = Guid.NewGuid();
        var @event    = CreateEvent(sessionId);

        bus.Publish(sessionId, @event);
        var reader = bus.Subscribe(sessionId);

        var received = await reader.ReadAsync();
        received.Should().Be(@event);
    }

    // ── Complete closes the channel ───────────────────────────────────────────

    [Fact]
    public async Task Complete_ClosesChannel_ReaderCompletesGracefully()
    {
        var bus       = CreateBus();
        var sessionId = Guid.NewGuid();

        var reader = bus.Subscribe(sessionId);
        bus.Complete(sessionId);

        // ReadAllAsync should complete without any items
        var items = new List<IAgentActivityEvent>();
        await foreach (var item in reader.ReadAllAsync())
            items.Add(item);

        items.Should().BeEmpty("completing the bus closes the channel with no items");
    }

    // ── Multiple events delivered in order ────────────────────────────────────

    [Fact]
    public async Task Publish_MultipleEvents_DeliveredInOrder()
    {
        var bus       = CreateBus();
        var sessionId = Guid.NewGuid();

        var reader = bus.Subscribe(sessionId);

        var events = Enumerable.Range(0, 5)
            .Select(i => (IAgentActivityEvent)new AgentActivityEvent("activity.step", sessionId, i, $"step-{i}", null, DateTime.UtcNow))
            .ToList();

        foreach (var e in events)
            bus.Publish(sessionId, e);

        bus.Complete(sessionId);

        var received = new List<IAgentActivityEvent>();
        await foreach (var item in reader.ReadAllAsync())
            received.Add(item);

        received.Should().HaveCount(5);
        received.Select(e => e.StepIndex).Should().BeInAscendingOrder();
    }

    // ── Sessions are isolated ─────────────────────────────────────────────────

    [Fact]
    public async Task Publish_ToSessionA_DoesNotDeliverToSessionB()
    {
        var bus      = CreateBus();
        var sessionA = Guid.NewGuid();
        var sessionB = Guid.NewGuid();

        var readerA = bus.Subscribe(sessionA);
        var readerB = bus.Subscribe(sessionB);

        bus.Publish(sessionA, CreateEvent(sessionA));
        bus.Complete(sessionA);
        bus.Complete(sessionB);

        var itemsA = new List<IAgentActivityEvent>();
        await foreach (var item in readerA.ReadAllAsync()) itemsA.Add(item);

        var itemsB = new List<IAgentActivityEvent>();
        await foreach (var item in readerB.ReadAllAsync()) itemsB.Add(item);

        itemsA.Should().HaveCount(1);
        itemsB.Should().BeEmpty("events for session A must not reach session B's channel");
    }
}
