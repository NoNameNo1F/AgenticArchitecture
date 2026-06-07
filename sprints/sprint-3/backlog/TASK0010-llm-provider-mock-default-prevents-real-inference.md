# TASK0010 — llm-provider - Mock provider seeded as default when API key absent

**Type:** bug
**Priority:** P0
**Estimated Effort:** S
**Status:** done
**Assigned Roles:** agent-software-engineer, agent-qa
**Reported by:** user
**Reported date:** 2026-06-06
**Closed date:** 2026-06-06

## Description

When `ANTHROPIC_API_KEY` is not set in the host environment, `SeedProvidersAsync` seeds the Mock provider as the default. The `docker-compose.yml` passes `ANTHROPIC_API_KEY: "${ANTHROPIC_API_KEY:-}"` (empty string fallback), so in any deployment where the key is not pre-configured the system silently falls back to Mock. Users see "Mock (built-in)" as the active provider and receive instant pre-scripted responses with no real LLM inference. The reasoning pipeline (ReAct iterations, Reflection critique loop, etc.) is simulated — not executed.

This is a P0 because the system presents itself as an AI agent demo while producing fake responses, misleading users and masking any real LLM integration bugs.

## Steps to Reproduce

1. Run `docker compose up --build` without setting `ANTHROPIC_API_KEY` in the host shell.
2. Open `localhost:3000/demo`.
3. Send any message.
4. Observe: response arrives in ~80 ms; provider panel shows "Mock (built-in)" as default/active.

## Expected Behaviour

- If `ANTHROPIC_API_KEY` is absent: the system starts with **no default provider**. The UI displays a clear onboarding banner: *"No LLM provider configured. Add an API key to get started."*
- The user is guided to configure a provider (via the provider panel) before sending the first message.
- If `ANTHROPIC_API_KEY` is present: Anthropic Claude is seeded as default; Mock is also seeded but **not** set as default.
- Mock provider remains available for explicit selection by the user; it is never set as the silent fallback.

## Actual Behaviour

- `SeedProvidersAsync` (`DependencyInjection.cs:~219`) uses `mockIsDefault = string.IsNullOrEmpty(apiKey)` — setting Mock as default whenever the key is empty.
- `MockLlmClient.cs:20` uses `Task.Delay(80)` — producing near-instant responses.
- The webapp shows no warning; users cannot tell they are receiving mock output.

## Root Cause Analysis

**File:** `src/AgentIntelligent.Infrastructure/Infrastructure/DependencyInjection.cs`
**Method:** `SeedProvidersAsync` (~line 218)

```csharp
var mockIsDefault = string.IsNullOrEmpty(apiKey);  // ← bug: makes Mock default when key absent
var mock = LlmProvider.Create(..., isDefault: mockIsDefault);
```

The intent was: "if no real key, at least make the demo usable." The consequence is: the system runs silently in fake mode with no user-visible indication.

**Fix:** Never set Mock as `isDefault`. When the API key is absent, seed Mock as an inactive/non-default provider and seed no default. The UI must detect the absence of a default provider and surface a configuration prompt.

## Acceptance Criteria

- [ ] AC1: Given `ANTHROPIC_API_KEY` is **not** set, When the API boots and `SeedProvidersAsync` runs, Then no provider has `IsDefault = true` and `GET /api/providers` returns an empty `isDefault` state.
- [ ] AC2: Given no default provider is configured, When the webapp loads `/demo`, Then a visible banner/empty-state message informs the user that no provider is configured and prompts them to add one.
- [ ] AC3: Given `ANTHROPIC_API_KEY` **is** set, When the API boots, Then Anthropic Claude is seeded as `isDefault = true` and Mock is seeded as `isDefault = false` (available but not active).
- [ ] AC4 (regression): Given an existing deployment with Mock as default, When the fix is deployed, Then the database is not corrupted — the migration or seed logic handles the `is_default` update gracefully.
- [ ] AC5 (negative): Given Mock provider is explicitly selected by the user in the provider panel, When a message is sent, Then Mock responses are returned (Mock remains a valid selectable option, just not the silent default).

## Affected Files

- `src/AgentIntelligent.Infrastructure/Infrastructure/DependencyInjection.cs:~218` — remove `mockIsDefault` logic; Mock always seeds as non-default
- `webapp/components/InfoPanel.tsx` — add empty-state / no-provider-configured banner
- `webapp/app/demo/page.tsx` — conditionally block input submission when no real provider is active

## Dependencies

None — no new migration required (seed data only, `is_default` column already exists).

## Technical Notes

- `ILlmProviderRepository.SetDefaultAsync` sets `is_default = TRUE` on one row and `FALSE` on all others. When no default is desired, simply do not call it after seeding.
- The webapp's `GET /api/providers` response already includes `isDefault` per provider — read this in `InfoPanel.tsx` to detect the no-default state.
- The fix must not change the Mock provider's availability — it must remain selectable. Only `isDefault` must change.
- Security note: the API key must remain in environment variables only — never hardcoded or committed.
- Reference: `knowledge/constraints.md` for any API key constraints; `rules/security-review.md` secrets section.
