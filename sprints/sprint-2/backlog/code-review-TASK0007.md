# Code Review: TASK0007 — Unified Chat Interface

**Reviewer:** agent-tech-lead
**Date:** 2026-06-06 (re-review after R1–R10 applied)
**Spec:** `sprints/sprint-2/backlog/TASK0007-chat-unified-agent-interface-spec.md`

---

## Re-review summary

All blocking and required items from the initial review (R1–R10) have been resolved. The implementation is now consistent with the approved spec, the layering is clean, and the test suite covers the full spec surface including the permissions matrix negative tests, MIME sniffing, and high-effort LLM routing.

Build: **0 errors, 0 warnings**. Test suite: **114 passed, 0 failed**.

---

## R1–R10 resolution

| # | Severity | Status | Fix applied |
| --- | --- | --- | --- |
| R1 | BLOCK | ✅ FIXED | `TASK0007-...-spec.md` status flipped to `Approved` |
| R2 | BLOCK | ✅ FIXED | `if (effort == Effort.High) return "PlanAndExecute"` removed; `BuildPrompt` now prepends effort context hint so LLM can choose PlanAndExecute or Reflection |
| R3 | BLOCK | ✅ FIXED | `ClassifyPatternAsync_HighEffort_AlwaysReturnsPlanAndExecute` replaced by two LLM-driven tests: one for PlanAndExecute, one for Reflection |
| R4 | BLOCK | ✅ FIXED | (Security F1) `ApiKeyAuthenticationHandler` reads `?token=` query param and sets proper `ClaimTypes.NameIdentifier` / `sub` claims; raw string fallback removed |
| R5 | BLOCK | ✅ FIXED | `ToSessionResponse` now returns typed `SessionResponse` record matching the `Produces<SessionResponse>` Swagger annotation |
| R6 | REQUIRED | ✅ FIXED | `IFileStorage` interface added to Application layer; `FileStorage` implementation added to Infrastructure; `ChatFacade.ProcessFilesAsync` delegates all `System.IO` calls through `IFileStorage`; `ChatFacadeTests` mocks `IFileStorage` |
| R7 | REQUIRED | ✅ FIXED | (Security F2) `FileValidator.SniffMimeAsync` added with magic-byte checks for PNG, JPEG, WEBP, PDF, and ZIP-block |
| R8 | REQUIRED | ✅ FIXED | 6 MIME-sniff tests added to `FileValidatorTests.cs`; 2 security regression tests added to `SessionOwnershipTests.cs` documenting 403/401 domain logic |
| R9 | REQUIRED | ✅ FIXED | `ILlmProviderRepository?` → `ILlmProviderRepository` (non-nullable); null-guard `providerRepo is not null` removed; DI registration exists for both in-memory and EF paths |
| R10 | REQUIRED | ✅ FIXED | `ChatFacade.SendMessageAsync` now subscribes to `IActivityEventBus` before any events are published, calls `Complete`, then drains the reader via `ReadAllAsync` and persists each `ActivityEventRecord` to the DB |

---

## Non-blocking suggestions (deferred follow-up tasks)

- **R2.1 — EffortStepLimitHelper → domain production code:** step-limit mapping in test helper; promote to `EffortPolicy` static class in production.
- **R2.2 — Typed `PatternClassifierOptions`:** replace `IConfiguration` injection with `IOptions<PatternClassifierOptions>` for stronger typing.
- **R2.3 — `DateTimeOffset` for `timestamptz`:** all `DateTime.UtcNow` usages should use `DateTimeOffset.UtcNow` for full Npgsql `timestamptz` compatibility.
- **R2.4 — Single `GetOrAdd` in `ActivityEventBus`:** redundant `TryGetValue` before `GetOrAdd` — simplify.
- **R2.5 — `ChatTurnResult` and `UploadedFile` separate files:** currently at the bottom of `ChatFacade.cs`; move to their own files if they grow.

These are non-blocking and acceptable as follow-up tasks in sprint 3.

---

## Outcome

**[x] APPROVED**

R1–R10 fully resolved. Non-blocking suggestions noted for Sprint 3 backlog. This PR may merge after the security gate and QA gate sign off.
