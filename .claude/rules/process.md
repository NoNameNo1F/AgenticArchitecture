# Project Process — SDD + TDD inside BMAD+C

> This is the canonical end-to-end delivery flow. Quynh (orchestrator) and every agent reference this file.
> Detailed mechanics live in `rules/sdd-tdd-workflow.md`. This file is the **map**.
> Stack-specific tool commands live in `knowledge/stack.md`.

---

## The loop, end to end

```
        ┌──────────────────────────────────────────────────────────────────────┐
        │                          BMAD+C (Quynh)                              │
        │                                                                      │
        │  Breakdown ─► Manage ─► Assemble ─► Deliver ─► Compact              │
        │      │           │          │          │          │                  │
        └──────┼───────────┼──────────┼──────────┼──────────┼──────────────────┘
               │           │          │          │          │
               ▼           ▼          ▼          ▼          ▼
   ┌────────────────────────────────────────────────────────────────────┐
   │ 1. STORY     2. SPEC     3. TDD     4. REVIEW   5. GATES   6. SHIP │
   └────────────────────────────────────────────────────────────────────┘
        BA          Tech Lead   SW Eng     Tech Lead    Sec + QA    CI
```

---

## Phase 0 — Definition of Ready (gate: inbox → backlog)

**Owner:** `agent-business-analyst`
**Gate:** A task enters `sprints/sprint-<N>/backlog/` **only** after passing the Definition of Ready checklist in `agents/business-analyst.md`. Tasks failing DoR stay in `sprints/sprint-<N>/inbox/` until fixed.

---

## Phase 1 — Story (Breakdown)

**Owner:** `agent-business-analyst`
**Input:** `knowledge/overview.md`, `knowledge/requirements.md`, sprint goal
**Output:** `sprints/sprint-<N>/backlog/TASK<NNNN>-<module>-<short-title>.md`

The BA decomposes a sprint goal into discrete, independently shippable tasks. Each task file contains:
- User story (As a / I want / So that)
- Acceptance criteria (Given/When/Then, testable)
- Out-of-scope notes
- Dependencies on other tasks

---

## Phase 2 — Spec (Breakdown, continued)

**Owner:** `agent-tech-lead`
**Input:** the task file from Phase 1
**Output:** `sprints/sprint-<N>/backlog/TASK<NNNN>-<module>-<short-title>-spec.md` (only when required — see `rules/sdd-tdd-workflow.md`)

The Tech Lead writes the SPEC.md: data model, API contracts, UI contracts, permissions matrix, test plan. If the decision is architecturally significant, an ADR is also written to `knowledge/architecture/decisions/`.

The spec must be marked `Approved` before Phase 3 begins.

In parallel, `agent-ux-ui-designer` produces or updates a design spec when the task touches UI.

---

## Phase 3 — TDD (Manage)

**Owner:** `agent-software-engineer`
**Input:** the task file + the approved SPEC.md + the design spec (if any)
**Output:** code + tests + a PR

The engineer runs the RED → GREEN → REFACTOR loop **per acceptance criterion**:

1. Write the failing test(s) for one criterion.
2. Write the minimum code to pass.
3. Refactor under the test guard, applying SOLID and the conventions in `knowledge/stack.md`.
4. Move to the next criterion.

Required reading before starting:
- `rules/sdd-tdd-workflow.md`
- `rules/solid-principles.md`
- `rules/code-standards.md`
- `knowledge/stack.md` — stack-specific conventions and tool commands
- `rules/ux-ui-design-skill.md` (if the task touches UI)
- `rules/playwright-e2e.md` (if the task adds a new user flow)

PR is opened against `dev` with the title `TASK<NNNN> — <module> - <imperative summary>`.

---

## Phase 4 — Review (Assemble)

**Owner:** `agent-tech-lead`
**Input:** the PR
**Output:** approval comment or "changes requested"

The Tech Lead reviews against:
- The SPEC.md — does the code do what the spec said?
- `rules/code-standards.md`, `rules/solid-principles.md`, `knowledge/stack.md`
- The code-review checklists at the end of each rule file

Conflicts between the design spec and the implementation are resolved here. The Tech Lead may dispatch the engineer for rework — that loop returns to Phase 3.

---

## Phase 5 — Gates (Deliver)

Two parallel reviews, both required.

### Security Gate
**Owner:** `agent-security-auditor`
**Input:** the PR + the SPEC.md
**Output:** `sprints/sprint-<N>/backlog/security-review-TASK<NNNN>.md` with APPROVED or REJECTED.

Runs the hard-block checklist in `rules/security-review.md`. A REJECTED outcome blocks the PR until issues are fixed.

### QA Gate
**Owner:** `agent-qa`
**Input:** the PR + the SPEC.md test plan
**Output:** sign-off comment on the PR

Runs the per-feature checklist in `agents/qa.md`, verifies unit + E2E coverage, runs the negative-permission tests from the SPEC's permissions matrix.

### CI Gate (automated)
**Owner:** GitHub Actions (`rules/ci-cd.md`)
**Input:** the PR commits
**Output:** green or red checks

Runs lint, type-check, unit + coverage, build, integration, e2e, security audit. A red check blocks merge.

**All three gates must be green.** No exceptions, no manual overrides.

---

## Phase 6 — Ship (Deliver, continued)

When all gates are green and all required reviewers have approved:
- The PR is squash-merged into `dev` by the Tech Lead.
- The task file's status moves to `done` in the sprint backlog.
- Quynh updates the sprint summary.

Production deploy from `main` happens on a separate cadence (sprint-end merge from `dev` → `main`), gated by the same CI pipeline.

---

## Phase 7 — Compact

**Owner:** Quynh
**Output:** updated `knowledge/`

After each merged task or at sprint end:
- New constraints discovered → `knowledge/constraints.md`
- New architectural decisions → `knowledge/architecture/` + ADR
- New invariants/patterns the agents should know → relevant `rules/*.md` updated
- Sprint summary written to `sprints/sprint-<N>/review/sprint-<N>-summary.md`

The next sprint starts with an accurate map.

---

## Quick reference: which agent reads which rule?

| Agent | Required rules (in `.claude/rules/`) |
|-------|--------------------------------------|
| `agent-business-analyst` | `code-standards`, `sdd-tdd-workflow` |
| `agent-tech-lead` | `code-standards`, `sdd-tdd-workflow`, `solid-principles`, `security-review`, `ci-cd`, `process`, `architecture-c4` + `knowledge/stack.md` |
| `agent-software-engineer` | `code-standards`, `sdd-tdd-workflow`, `solid-principles`, `ux-ui-design-skill`, `playwright-e2e` + `knowledge/stack.md` |
| `agent-ux-ui-designer` | `ux-ui-design-skill`, `code-standards` |
| `agent-security-auditor` | `security-review`, `code-standards` + `knowledge/stack.md` |
| `agent-qa` | `sdd-tdd-workflow`, `playwright-e2e`, `code-standards`, `security-review` + `knowledge/stack.md` |
