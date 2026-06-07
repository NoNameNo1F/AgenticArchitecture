# TASK0001 — llm - Add Ollama LLM client

**Agent:** agent-software-engineer
**Sprint:** 1
**Status:** backlog
**Dependencies:** none

## User Story
As a developer running AgentIntelligent on a local machine with a GPU,
I want to use a locally-hosted Ollama model as the LLM provider,
So that I can run the full agentic pipeline without an internet connection or API key.

## Acceptance Criteria

- [ ] `OllamaLlmClient` implements `ILlmClient` using the Ollama REST API (OpenAI-compatible endpoint at `{baseUrl}/api/chat`)
- [ ] Supports `history` for multi-turn conversation (injects prior turns as messages)
- [ ] `LlmClientFactory` routes `ProviderType.Ollama` to `OllamaLlmClient` instead of throwing
- [ ] `OllamaLlmClient` is configurable: base URL (default `http://localhost:11434`) and model ID come from `LlmProvider` aggregate
- [ ] No new NuGet package required — uses `System.Net.Http.Json` which is already in the SDK
- [ ] Build passes with 0 errors

## Out of Scope
- Streaming responses
- Ollama model management endpoints (pull, list)
- Health check for Ollama availability

## Notes
Ollama exposes an OpenAI-compatible API at `/v1/chat/completions`. Use that endpoint.
Model to test with: `qwen2.5-coder:7b-instruct-q4_K_M` (user's local model).
