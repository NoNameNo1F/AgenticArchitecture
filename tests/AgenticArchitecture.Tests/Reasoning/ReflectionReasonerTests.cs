using AgenticArchitecture.Abstractions;
using AgenticArchitecture.Models;
using AgenticArchitecture.Reasoning;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace AgenticArchitecture.Tests.Reasoning;

public class ReflectionReasonerTests
{
    private readonly Mock<ILlmClient> _llmMock = new();
    private readonly ReflectionReasoner _sut;

    public ReflectionReasonerTests()
    {
        _sut = new ReflectionReasoner(_llmMock.Object, NullLogger<ReflectionReasoner>.Instance);
    }

    [Fact]
    public async Task ReasonAsync_CallsLlmThreeTimes_ForThreePhases()
    {
        _llmMock.Setup(c => c.GenerateAsync(
                It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyList<HistoryTurn>?>()))
            .ReturnsAsync("phase response");

        await _sut.ReasonAsync(new ReasoningRequest { Query = "review the code quality" });

        _llmMock.Verify(c => c.GenerateAsync(
            It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyList<HistoryTurn>?>()), Times.Exactly(3));
    }

    [Fact]
    public async Task ReasonAsync_OutputContainsAllThreePhaseLabels()
    {
        _llmMock.SetupSequence(c => c.GenerateAsync(
                It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyList<HistoryTurn>?>()))
            .ReturnsAsync("initial answer text")
            .ReturnsAsync("critique text")
            .ReturnsAsync("refined answer text");

        var result = await _sut.ReasonAsync(new ReasoningRequest { Query = "evaluate this" });

        result.FinalAnswer.Should().Contain("INITIAL ANSWER");
        result.FinalAnswer.Should().Contain("CRITIQUE");
        result.FinalAnswer.Should().Contain("REFINED ANSWER");
    }

    [Fact]
    public async Task ReasonAsync_PassesHistoryOnlyToFirstLlmCall()
    {
        var callIndex = 0;
        IReadOnlyList<HistoryTurn>? firstCallHistory = null;
        IReadOnlyList<HistoryTurn>? secondCallHistory = new List<HistoryTurn> { new("x", "x") }; // sentinel

        _llmMock.Setup(c => c.GenerateAsync(
                It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyList<HistoryTurn>?>()))
            .Callback<string, string, CancellationToken, IReadOnlyList<HistoryTurn>?>(
                (_, _, _, h) =>
                {
                    if (callIndex == 0) firstCallHistory = h;
                    if (callIndex == 1) secondCallHistory = h;
                    callIndex++;
                })
            .ReturnsAsync("response");

        var history = new List<HistoryTurn> { new("user", "prior") };
        await _sut.ReasonAsync(new ReasoningRequest { Query = "improve this", History = history });

        firstCallHistory.Should().NotBeNull("history should be injected on first call");
        secondCallHistory.Should().BeNull("subsequent calls don't need conversation history");
    }
}
