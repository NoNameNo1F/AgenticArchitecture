using AgentIntelligent.Application.Chat;
using AgentIntelligent.Application.Interfaces;
using AgentIntelligent.Domain.Aggregates;
using AgentIntelligent.Domain.Repositories;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace AgenticArchitecture.Tests.Chat;

/// <summary>
/// Tests for <see cref="ChatFacade"/> orchestration.
/// All dependencies are mocked so no I/O occurs.
/// </summary>
public class ChatFacadeTests
{
    private static readonly Guid SessionId = Guid.NewGuid();

    private static ChatSession CreateSession(string userId = "user-1") =>
        ChatSession.Create(userId, effort: Effort.Balanced);

    private static (ChatFacade facade, Mock<IChatSessionRepository> repo, Mock<IPatternClassifier> classifier, Mock<IReasoningOrchestrator> orchestrator, Mock<IActivityEventBus> bus)
        BuildFacade(ChatSession? session = null, string pattern = "ReAct", string answer = "final answer")
    {
        var repoMock         = new Mock<IChatSessionRepository>();
        var classifierMock   = new Mock<IPatternClassifier>();
        var orchestratorMock = new Mock<IReasoningOrchestrator>();
        var busMock          = new Mock<IActivityEventBus>();
        var fileStorageMock  = new Mock<IFileStorage>();

        var s = session ?? CreateSession();

        repoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(s);
        repoMock.Setup(r => r.GetTurnsBySessionAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([]);
        repoMock.Setup(r => r.SaveTurnAsync(It.IsAny<SessionTurn>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
        repoMock.Setup(r => r.SaveActivityEventAsync(It.IsAny<ActivityEventRecord>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

        classifierMock
            .Setup(c => c.ClassifyPatternAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Effort>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(pattern);

        orchestratorMock
            .Setup(o => o.ProcessAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<AgentIntelligent.Domain.ValueObjects.ConversationTurn>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OrchestratorResponse { FinalAnswer = answer, Success = true });

        // Subscribe returns a completed channel so PersistActivityEventsAsync drains immediately
        var completedChannel = System.Threading.Channels.Channel.CreateUnbounded<IAgentActivityEvent>();
        completedChannel.Writer.Complete();
        busMock.Setup(b => b.Subscribe(It.IsAny<Guid>())).Returns(completedChannel.Reader);

        fileStorageMock
            .Setup(f => f.SaveFileAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(("/tmp/test-file", (string?)null));

        var facade = new ChatFacade(
            repoMock.Object,
            classifierMock.Object,
            orchestratorMock.Object,
            busMock.Object,
            fileStorageMock.Object,
            NullLogger<ChatFacade>.Instance);

        return (facade, repoMock, classifierMock, orchestratorMock, busMock);
    }

    // ── Full happy path ────────────────────────────────────────────────────────

    [Fact]
    public async Task SendMessageAsync_HappyPath_ReturnsTurnResultWithPattern()
    {
        var (facade, _, _, _, _) = BuildFacade(pattern: "ReAct", answer: "The answer is 42");

        var result = await facade.SendMessageAsync(SessionId, "What is 6×7?", [], CancellationToken.None);

        result.Should().NotBeNull();
        result.Role.Should().Be("assistant");
        result.Content.Should().Be("The answer is 42");
        result.ChosenPattern.Should().Be("ReAct");
    }

    // ── Classifier is called with the session's effort ─────────────────────────

    [Fact]
    public async Task SendMessageAsync_CallsClassifier_WithSessionEffort()
    {
        var session = ChatSession.Create("user-1", effort: Effort.High);
        var (facade, _, classifierMock, _, _) = BuildFacade(session);

        await facade.SendMessageAsync(SessionId, "Deep analysis please", [], CancellationToken.None);

        classifierMock.Verify(c =>
            c.ClassifyPatternAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                Effort.High,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // ── User turn is saved before orchestrator call ────────────────────────────

    [Fact]
    public async Task SendMessageAsync_SavesUserTurn_BeforeOrchestration()
    {
        var (facade, repoMock, _, orchestratorMock, _) = BuildFacade();
        var callOrder = new List<string>();

        repoMock.Setup(r => r.SaveTurnAsync(It.IsAny<SessionTurn>(), It.IsAny<CancellationToken>()))
                .Callback<SessionTurn, CancellationToken>((t, _) => callOrder.Add($"save-turn-{t.Role}"))
                .Returns(Task.CompletedTask);

        orchestratorMock
            .Setup(o => o.ProcessAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<AgentIntelligent.Domain.ValueObjects.ConversationTurn>>(), It.IsAny<CancellationToken>()))
            .Callback(() => callOrder.Add("orchestrate"))
            .ReturnsAsync(new OrchestratorResponse { FinalAnswer = "ok", Success = true });

        await facade.SendMessageAsync(SessionId, "hello", [], CancellationToken.None);

        callOrder.Should().StartWith(["save-turn-user"], "user turn must be persisted before orchestration");
        callOrder.Should().Contain("orchestrate");
        callOrder.Should().Contain("save-turn-assistant");
    }

    // ── No files: no file context injected ────────────────────────────────────

    [Fact]
    public async Task SendMessageAsync_NoFiles_AttachmentCountIsZero()
    {
        var (facade, _, _, _, _) = BuildFacade();
        var result = await facade.SendMessageAsync(SessionId, "Text only", [], CancellationToken.None);
        result.AttachmentCount.Should().Be(0);
    }

    // ── With files: attachmentCount reflects file count ──────────────────────

    [Fact]
    public async Task SendMessageAsync_WithFiles_AttachmentCountMatchesFileCount()
    {
        var (facade, _, _, _, _) = BuildFacade();

        var files = new[]
        {
            new UploadedFile("file.txt", "text/plain", 100, new MemoryStream("hello"u8.ToArray())),
            new UploadedFile("data.csv", "text/csv",   200, new MemoryStream("a,b\n1,2"u8.ToArray()))
        };

        var result = await facade.SendMessageAsync(SessionId, "Analyse these", files, CancellationToken.None);
        result.AttachmentCount.Should().Be(2);
    }

    // ── Session not found throws ───────────────────────────────────────────────

    [Fact]
    public async Task SendMessageAsync_SessionNotFound_ThrowsInvalidOperation()
    {
        var repoMock = new Mock<IChatSessionRepository>();
        repoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ChatSession?)null);

        var facade = new ChatFacade(
            repoMock.Object,
            Mock.Of<IPatternClassifier>(),
            Mock.Of<IReasoningOrchestrator>(),
            Mock.Of<IActivityEventBus>(),
            Mock.Of<IFileStorage>(),
            NullLogger<ChatFacade>.Instance);

        var act = async () => await facade.SendMessageAsync(Guid.NewGuid(), "hi", [], CancellationToken.None);
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    // ── Activity events published ─────────────────────────────────────────────

    [Fact]
    public async Task SendMessageAsync_PublishesActivityStartAndComplete()
    {
        var (facade, _, _, _, busMock) = BuildFacade();

        await facade.SendMessageAsync(SessionId, "go", [], CancellationToken.None);

        busMock.Verify(b => b.Publish(It.IsAny<Guid>(),
            It.Is<IAgentActivityEvent>(e => e.Type == "activity.start")), Times.AtLeastOnce);

        busMock.Verify(b => b.Publish(It.IsAny<Guid>(),
            It.Is<IAgentActivityEvent>(e => e.Type == "activity.complete")), Times.Once);
    }
}
