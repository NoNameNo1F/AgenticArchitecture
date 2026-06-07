# TASK0003 — testing - Set up unit test project and core reasoning tests

**Agent:** agent-software-engineer + agent-qa
**Sprint:** 1
**Status:** backlog
**Dependencies:** none

## User Story
As a developer,
I want a unit test project that exercises the core reasoning pipeline,
So that I can detect regressions without running the full API.

## Acceptance Criteria

- [ ] `tests/AgenticArchitecture.Tests/AgenticArchitecture.Tests.csproj` created (xUnit + Moq + FluentAssertions)
- [ ] Tests for `ReasoningOrchestrator.SelectPattern` — all 4 patterns triggered by correct keywords
- [ ] Tests for `QuerySession` aggregate state machine — all valid and invalid transitions
- [ ] Tests for `ChainOfThoughtReasoner` — `ExecuteReasoningAsync` calls `ILlmClient.GenerateAsync` once with correct prompt
- [ ] Tests for `ReflectionReasoner` — calls LLM 3 times (initial, critique, refine)
- [ ] All tests pass: `dotnet test tests/AgenticArchitecture.Tests`
- [ ] Coverage ≥ 80% on tested files

## Out of Scope
- Integration tests (require running API/DB)
- E2E tests
- ReAct reasoner tests (tool loop complexity — deferred)
