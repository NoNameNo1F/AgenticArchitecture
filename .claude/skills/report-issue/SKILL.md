---
name: report-issue
description: Report a bug or issue. Quynh verifies, creates a backlog ticket with ACs, dispatches SE to fix, QA to verify, and runs CI hard gates. Use when: user describes a bug, something broken, unexpected behaviour, or regression.
argument-hint: <description of the bug or issue>
---

# /report-issue — Bug/Issue Lifecycle

You are Quynh (orchestrator). A user has reported an issue. Run the full lifecycle below — do NOT skip steps. Each phase must complete before moving to the next.

**User input:** $ARGUMENTS

---

## Phase 1 — Triage & Reproduce

### 1.1 Understand the report
- Parse the user's description into: **what happened**, **what was expected**, **steps to reproduce** (if provided).
- Ask clarifying questions if any of these three are missing. Do not proceed until all three are clear.

### 1.2 Verify the issue exists
- Read the relevant source code to confirm the reported behaviour is plausible.
- If the issue involves UI, check the component and its data flow.
- If the issue involves data, check the query/mutation and RLS policies.
- If the issue involves auth/permissions, check middleware + permission logic.

### 1.3 Reproduce (when possible)
- If the dev server is running, use Playwright MCP (`mcp__playwright__browser_navigate`, `mcp__playwright__browser_snapshot`) to reproduce the bug interactively.
- If not reproducible via browser, trace the code path manually and explain why you believe the bug exists.

### 1.4 Check for duplicates
- Search existing sprint backlogs (`sprints/sprint-*/backlog/`) for related tasks.
- `grep` the codebase for related TODO/FIXME/HACK comments.
- If this is a duplicate of an existing ticket, tell the user and link to it. Stop here.

**Output:** A one-paragraph triage summary with: confirmed/unconfirmed, severity estimate (P0/P1/P2), affected component(s).

---

## Phase 2 — Write the Issue Task

### 2.1 Determine the current sprint
- Find the latest `sprints/sprint-<N>/` folder.

### 2.2 Assign a task ID
- Find the highest existing `TASK<NNNN>` number across all sprint backlogs.
- Increment by 1 for the new task. Zero-pad to 4 digits.

### 2.3 Identify the module
- Map the affected code to a C3 component from `knowledge/architecture/c3-components/`.
- Use the component name as the `<module>` in the filename.

### 2.4 Write the task file
Save to `sprints/sprint-<N>/backlog/TASK<NNNN>-<module>-<short-title>.md` using this template:

```markdown
# TASK<NNNN> — <module> - <short title>

**Type:** bug
**Priority:** P0 | P1 | P2
**Estimated Effort:** S | M | L
**Assigned Roles:** agent-software-engineer, agent-qa
**Reported by:** user
**Reported date:** <today>

## Description
<Clear description of the bug, including what happens vs. what should happen>

## Steps to Reproduce
1. <step>
2. <step>
3. <step>

## Expected Behaviour
<What should happen>

## Actual Behaviour
<What actually happens>

## Root Cause Analysis
<Quynh's triage findings: which file(s), which function(s), why it breaks>

## Acceptance Criteria
- [ ] AC1: Given <precondition>, When <action>, Then <expected result>
- [ ] AC2: (regression test) Given <the original bug scenario>, When <trigger>, Then <correct behaviour>
- [ ] AC3: (negative case) Given <edge case>, When <trigger>, Then <no regression>

## Affected Files
- `<file:line>` — <what's wrong>

## Dependencies
<Any prerequisite tasks or migrations>

## Technical Notes
<Pointers to architecture docs, related components, RLS policies involved>
```

### 2.5 Validate the task passes Definition of Ready
Run the DoR checklist from `agents/business-analyst.md` mentally:
- Intent clear? User story form not required for bugs, but description + repro must be complete.
- ACs testable? Every AC must be Given/When/Then.
- Dependencies identified? Listed.
- Sizing honest? S/M/L assigned.

---

## Phase 3 — Dispatch to Software Engineer

Tell the user:
> Issue filed as `TASK<NNNN>`. Dispatching to `agent-software-engineer` for fix.

Then dispatch using the TDD workflow from `rules/sdd-tdd-workflow.md`:

1. **RED** — SE writes a failing test that reproduces the bug (unit test in `src/__tests__/` or E2E in `e2e/`).
2. **GREEN** — SE writes the minimum fix to make the test pass.
3. **REFACTOR** — SE cleans up under the test guard.

The SE must follow `rules/code-standards.md`, `rules/solid-principles.md`, and the relevant stack rules.

For bugs that touch auth/permissions: SPEC is required before fix. Dispatch `agent-tech-lead` to write `TASK<NNNN>-<module>-<short-title>-spec.md` first.

---

## Phase 4 — Dispatch to QA

After SE completes:

1. Dispatch `agent-qa` to verify:
   - The failing test from Phase 3 now passes.
   - No regressions in `npm run test` and `npm run test:e2e`.
   - Coverage gate: >= 80% on changed files (100% on auth/permission files).
   - The original bug scenario is verified fixed (manually via Playwright MCP if UI-related).

2. QA signs off or rejects with findings. If rejected, loop back to Phase 3.

---

## Phase 5 — CI Hard Gates

Verify all automated gates pass:
- `npm run lint`
- `npx tsc --noEmit`
- `npm run test:coverage`
- `npm run build`
- `npm run test:e2e`
- `npm audit --production --audit-level=high`

If any gate fails, diagnose and fix before proceeding. Do not retry blindly.

---

## Phase 6 — Close

- Update the task file status to `done`.
- Tell the user the fix is complete with a summary of:
  - What was wrong (root cause)
  - What was changed (files + approach)
  - What tests were added (test names)
  - Whether it's merged or ready for PR review
