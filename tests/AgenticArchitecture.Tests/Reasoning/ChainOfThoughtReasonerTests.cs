using AgenticArchitecture.Abstractions;
using AgenticArchitecture.Models;
using AgenticArchitecture.Reasoning;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace AgenticArchitecture.Tests.Reasoning;

public class ChainOfThoughtReasonerTests
{
    private readonly Mock<ILlmClient> _llmMock = new();
    private readonly ChainOfThoughtReasoner _sut;

    public ChainOfThoughtReasonerTests()
    {
        _sut = new ChainOfThoughtReasoner(_llmMock.Object, NullLogger<ChainOfThoughtReasoner>.Instance);
    }

    [Fact]
    public async Task ReasonAsync_CallsLlmExactlyOnce()
    {
        _llmMock.Setup(c => c.GenerateAsync(
                It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyList<HistoryTurn>?>()))
            .ReturnsAsync("Step 1: ...\nFinal Answer: done.");

        await _sut.ReasonAsync(new ReasoningRequest { Query = "explain X" });

        _llmMock.Verify(c => c.GenerateAsync(
            It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyList<HistoryTurn>?>()), Times.Once);
    }

    [Fact]
    public async Task ReasonAsync_IncludesQueryInPrompt()
    {
        string? capturedPrompt = null;
        _llmMock.Setup(c => c.GenerateAsync(
                It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyList<HistoryTurn>?>()))
            .Callback<string, string, CancellationToken, IReadOnlyList<HistoryTurn>?>(
                (prompt, _, _, _) => capturedPrompt = prompt)
            .ReturnsAsync("answer");

        await _sut.ReasonAsync(new ReasoningRequest { Query = "what is the capital of France?" });

        capturedPrompt.Should().Contain("what is the capital of France?");
    }

    [Fact]
    public async Task ReasonAsync_PassesHistoryToLlm()
    {
        IReadOnlyList<HistoryTurn>? capturedHistory = null;
        _llmMock.Setup(c => c.GenerateAsync(
                It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyList<HistoryTurn>?>()))
            .Callback<string, string, CancellationToken, IReadOnlyList<HistoryTurn>?>(
                (_, _, _, history) => capturedHistory = history)
            .ReturnsAsync("answer");

        var history = new List<HistoryTurn>
        {
            new("user", "prior question"),
            new("assistant", "prior answer")
        };

        await _sut.ReasonAsync(new ReasoningRequest { Query = "follow-up", History = history });

        capturedHistory.Should().NotBeNull();
        capturedHistory!.Count.Should().Be(2);
    }

    [Fact]
    public async Task ReasonAsync_LlmThrows_ReturnsFailedResult()
    {
        _llmMock.Setup(c => c.GenerateAsync(
                It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyList<HistoryTurn>?>()))
            .ThrowsAsync(new HttpRequestException("connection refused"));

        var result = await _sut.ReasonAsync(new ReasoningRequest { Query = "anything" });

        result.Success.Should().BeFalse();
        result.FinalAnswer.Should().Contain("connection refused");
    }

    [Fact]
    public async Task ReasonAsync_ReturnsLlmResponseAsAnswer()
    {
        const string expected = "Step 1: think. Final Answer: 42.";
        _llmMock.Setup(c => c.GenerateAsync(
                It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyList<HistoryTurn>?>()))
            .ReturnsAsync(expected);

        var result = await _sut.ReasonAsync(new ReasoningRequest { Query = "what is 6*7?" });

        result.FinalAnswer.Should().Be(expected);
        result.Success.Should().BeTrue();
        result.Pattern.Should().Be(ReasoningPattern.ChainOfThought);
    }
}
