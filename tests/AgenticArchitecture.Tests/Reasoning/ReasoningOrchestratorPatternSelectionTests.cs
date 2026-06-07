using AgenticArchitecture.Abstractions;
using AgenticArchitecture.Models;
using AgenticArchitecture.Reasoning;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
// ReSharper disable once RedundantUsingDirective
using System.Collections.Generic;

namespace AgenticArchitecture.Tests.Reasoning;

/// <summary>
/// Tests the keyword-based pattern selection logic inside ReasoningOrchestrator.
/// Covers every expected routing decision so a keyword change is caught immediately.
/// </summary>
public class ReasoningOrchestratorPatternSelectionTests
{
    private readonly ReasoningOrchestrator _orchestrator;
    private readonly Mock<ILlmClient> _llmMock = new();

    public ReasoningOrchestratorPatternSelectionTests()
    {
        // Arrange shared: stub reasoners that return a fixed string
        _llmMock.Setup(c => c.GenerateAsync(
                It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyList<HistoryTurn>?>()))
            .ReturnsAsync("mock answer");

        var reasoners = new IReasoner[]
        {
            new ChainOfThoughtReasoner(_llmMock.Object, NullLogger<ChainOfThoughtReasoner>.Instance),
            new ReActReasoner(_llmMock.Object, new NoOpToolExecutor(), NullLogger<ReActReasoner>.Instance),
            new PlanAndExecuteReasoner(_llmMock.Object, NullLogger<PlanAndExecuteReasoner>.Instance),
            new ReflectionReasoner(_llmMock.Object, NullLogger<ReflectionReasoner>.Instance),
        };

        var contextManagerMock = new Mock<IContextManager>();
        contextManagerMock.Setup(m => m.BuildPayload(It.IsAny<IEnumerable<ContextMessage>>()))
            .Returns(new ConversationPayload { SystemPrompt = "", EstimatedTokens = 0 });

        _orchestrator = new ReasoningOrchestrator(
            reasoners,
            contextManagerMock.Object,
            Array.Empty<IContextProvider>(),
            NullLogger<ReasoningOrchestrator>.Instance);
    }

    [Theory]
    [InlineData("Explain how the system works")]
    [InlineData("What is the difference between X and Y")]
    [InlineData("Describe the architecture")]
    public async Task ProcessAsync_AnalyticalQuery_SelectsChainOfThought(string query)
    {
        var result = await _orchestrator.ProcessAsync(query);
        result.SelectedPattern.Should().Be(ReasoningPattern.ChainOfThought);
    }

    [Theory]
    [InlineData("Find all .cs files in the project")]
    [InlineData("Search for usages of ILlmClient")]
    [InlineData("List all registered providers")]
    [InlineData("Get the current session status")]
    public async Task ProcessAsync_RetrievalQuery_SelectsReAct(string query)
    {
        var result = await _orchestrator.ProcessAsync(query);
        result.SelectedPattern.Should().Be(ReasoningPattern.ReAct);
    }

    [Theory]
    [InlineData("Build a plan to implement OAuth")]
    [InlineData("Create a new endpoint for X")]
    [InlineData("Implement the persistence layer")]
    [InlineData("Set up a docker-compose file")]
    public async Task ProcessAsync_BuildQuery_SelectsPlanAndExecute(string query)
    {
        var result = await _orchestrator.ProcessAsync(query);
        result.SelectedPattern.Should().Be(ReasoningPattern.PlanAndExecute);
    }

    [Theory]
    [InlineData("Review the ReActReasoner and improve error handling")]
    [InlineData("Critique the current API design")]
    [InlineData("Evaluate the security posture of the auth layer")]
    [InlineData("Refactor the orchestrator for better SOLID compliance")]
    public async Task ProcessAsync_ReviewQuery_SelectsReflection(string query)
    {
        var result = await _orchestrator.ProcessAsync(query);
        result.SelectedPattern.Should().Be(ReasoningPattern.Reflection);
    }

    [Fact]
    public async Task ProcessAsync_ReturnsSelectionReason()
    {
        var result = await _orchestrator.ProcessAsync("Explain the system");
        result.SelectionReason.Should().NotBeNullOrWhiteSpace();
    }

    // ── Stub tool executor (ReAct requires one) ────────────────────────────
    private sealed class NoOpToolExecutor : IToolExecutor
    {
        public Task<string> ExecuteAsync(string toolName, Dictionary<string, object> arguments, CancellationToken ct = default)
            => Task.FromResult("no-op");

        public string GetToolDescriptions() => "no tools";
    }
}
