# TASK0002 — llm - Add OpenAI LLM client

**Agent:** agent-software-engineer
**Sprint:** 1
**Status:** backlog
**Dependencies:** none

## User Story
As a developer,
I want to use OpenAI GPT models as the LLM provider,
So that I have a second production-grade cloud option alongside Anthropic Claude.

## Acceptance Criteria

- [ ] `OpenAiLlmClient` implements `ILlmClient` using `OpenAI` NuGet package (`OpenAI` >= 2.1)
- [ ] Supports `history` for multi-turn conversation
- [ ] `LlmClientFactory` routes `ProviderType.OpenAI` to `OpenAiLlmClient`
- [ ] Also handles `ProviderType.Zhipu` using the same client with a custom `BaseUrl` (Zhipu is OpenAI-compatible)
- [ ] Build passes with 0 errors

## Out of Scope
- Streaming
- Function calling / tool use via OpenAI API
- Image/vision models
