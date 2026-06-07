using AgentIntelligent.Application.Chat;
using AgentIntelligent.Application.Interfaces;
using AgentIntelligent.Domain.Aggregates;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace AgenticArchitecture.Tests.Chat;

/// <summary>
/// Tests for <see cref="PatternClassifier"/> pattern selection logic.
/// Uses mocked <see cref="IReasoningOrchestrator"/> so no LLM calls are made.
/// </summary>
public class PatternClassifierTests
{
    private static PatternClassifier BuildClassifier(
        string llmResponse,
        bool timeoutOnCall = false,
        IConfiguration? config = null)
    {
        var mockOrchestrator = new Mock<IReasoningOrchestrator>();

        if (timeoutOnCall)
        {
            mockOrchestrator
                .Setup(o => o.ProcessAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new OperationCanceledException());
        }
        else
        {
            var response = new OrchestratorResponse { FinalAnswer = llmResponse, Success = true };
            mockOrchestrator
                .Setup(o => o.ProcessAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(response);
        }

        var configuration = config ?? new ConfigurationBuilder().Build();
        var logger = NullLogger<PatternClassifier>.Instance;

        return new PatternClassifier(mockOrchestrator.Object, configuration, logger);
    }

    // ── Effort.Low always returns ChainOfThought ───────────────────────────────

    [Fact]
    public async Task ClassifyPatternAsync_LowEffort_AlwaysReturnsChainOfThought()
    {
        var classifier = BuildClassifier("PlanAndExecute"); // LLM says PlanAndExecute
        var result = await classifier.ClassifyPatternAsync("q", "", Effort.Low);
        result.Should().Be("ChainOfThought", "Low effort must always use ChainOfThought");
    }

    // ── Effort.High: LLM choice is respected (PlanAndExecute or Reflection) ───

    [Fact]
    public async Task ClassifyPatternAsync_HighEffort_LlmReturnsPlanAndExecute_ReturnsPlanAndExecute()
    {
        var classifier = BuildClassifier("PlanAndExecute");
        var result = await classifier.ClassifyPatternAsync("q", "", Effort.High);
        result.Should().Be("PlanAndExecute", "High effort should not override LLM when it selects PlanAndExecute");
    }

    [Fact]
    public async Task ClassifyPatternAsync_HighEffort_LlmReturnsReflection_ReturnsReflection()
    {
        var classifier = BuildClassifier("Reflection");
        var result = await classifier.ClassifyPatternAsync("q", "", Effort.High);
        result.Should().Be("Reflection", "High effort should not override LLM when it selects Reflection");
    }

    // ── Balanced effort: LLM choice respected ─────────────────────────────────

    [Theory]
    [InlineData("ChainOfThought")]
    [InlineData("ReAct")]
    [InlineData("PlanAndExecute")]
    [InlineData("Reflection")]
    public async Task ClassifyPatternAsync_BalancedEffort_ReturnsLlmChosenPattern(string llmPattern)
    {
        var classifier = BuildClassifier(llmPattern);
        var result = await classifier.ClassifyPatternAsync("complex query", "", Effort.Balanced);
        result.Should().Be(llmPattern);
    }

    // ── Timeout falls back to ReAct ────────────────────────────────────────────

    [Fact]
    public async Task ClassifyPatternAsync_OnTimeout_FallsBackToReAct()
    {
        var classifier = BuildClassifier("", timeoutOnCall: true);
        var result = await classifier.ClassifyPatternAsync("q", "", Effort.Balanced);
        result.Should().Be("ReAct", "timeout must fall back to ReAct");
    }

    // ── Unknown LLM response falls back to ReAct ───────────────────────────────

    [Fact]
    public async Task ClassifyPatternAsync_LlmReturnsUnknownPattern_FallsBackToReAct()
    {
        var classifier = BuildClassifier("I don't know which pattern to use");
        var result = await classifier.ClassifyPatternAsync("q", "", Effort.Balanced);
        result.Should().Be("ReAct", "unknown LLM response must fall back to ReAct");
    }

    // ── Configurable prompt from appsettings ──────────────────────────────────

    [Fact]
    public async Task ClassifyPatternAsync_UsesConfiguredPromptTemplate()
    {
        var mockOrchestrator = new Mock<IReasoningOrchestrator>();
        string? capturedQuery = null;

        mockOrchestrator
            .Setup(o => o.ProcessAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, CancellationToken>((q, _) => capturedQuery = q)
            .ReturnsAsync(new OrchestratorResponse { FinalAnswer = "ReAct", Success = true });

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Agent:PatternSelectionPrompt"] = "Custom prompt: {query}"
            })
            .Build();

        var classifier = new PatternClassifier(mockOrchestrator.Object, config, NullLogger<PatternClassifier>.Instance);
        await classifier.ClassifyPatternAsync("my question", "", Effort.Balanced);

        capturedQuery.Should().Contain("Custom prompt: my question");
    }
}
