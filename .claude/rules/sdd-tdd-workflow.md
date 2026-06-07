# SDD + TDD Workflow

> This rule is **mandatory** for `agent-tech-lead`, `agent-software-engineer`, and `agent-qa`.
> Tool-specific commands (test runner, build tool, coverage reporter) are in `knowledge/stack.md`.

Spec-Driven Development (SDD) defines **what** to build before **how**. Test-Driven Development (TDD) defines **how to verify** before **how to implement**. Together they form the project's primary delivery loop.

---

## When SPEC.md is required

A `SPEC.md` is required for any task that:

- Adds a new user-facing feature or endpoint
- Introduces a new database table, authorization policy, or migration
- Changes an API contract (endpoint signature, request/response shape)
- Crosses two or more agent boundaries (e.g. UX + backend + auth)
- Touches authentication, authorisation, or RBAC

A `SPEC.md` is **not required** for trivial bug fixes, copy edits, dependency bumps, or test-only changes — those go straight to TDD.

---

## SPEC.md location and template

Co-located with the task file:

```text
sprints/sprint-<N>/backlog/TASK<NNNN>-<module>-<short-title>.md          ← BA task (what + acceptance criteria)
sprints/sprint-<N>/backlog/TASK<NNNN>-<module>-<short-title>-spec.md     ← Tech Lead spec (how)
```

### Template

```markdown
# SPEC: TASK<NNNN> — <module> - <short title>

**Owner:** agent-tech-lead
**Status:** Draft | Approved | Superseded
**Related ADR:** knowledge/architecture/decisions/NNNN-*.md (if any)
**Linked task:** sprints/sprint-<N>/backlog/TASK<NNNN>-<module>-<short-title>.md

## 1. Context
Why this exists. Constraints from `knowledge/constraints.md` that apply.

## 2. Goals & Non-goals
- Goals: bullet list of measurable outcomes
- Non-goals: explicit list of what this spec does **not** cover

## 2.5 Solution Approach

### 2.5.1 Approach in plain language
2–4 sentences explaining the chosen technical approach. The reader
should be able to summarise it back to you. No jargon-soup.

### 2.5.2 Alternatives considered (and rejected)
| Option | Why rejected |
|--------|--------------|
| ...    | ...          |

At least one alternative. "There was no other way" is almost never true.

### 2.5.3 Diagrams (mandatory — at least one)
Mermaid diagrams embedded inline. Choose what fits the task:
- **ER diagram** for new tables/relations
- **Sequence diagram** for any multi-actor flow (auth, approval, webhook)
- **State machine** for anything with statuses (workflow instance, invitation)
- **Component/layering diagram** for cross-cutting refactors
- **Decision tree** for permission/authorisation logic

### 2.5.4 Runtime walk-through
Pick one representative request and trace it end-to-end through every
layer (API → application service → domain → data access → response).

### 2.5.5 Failure modes
| Failure | Detection | Response |
|---------|-----------|----------|
| ...     | ...       | ...      |

At least one failure mode per external dependency or state mutation.

### 2.5.6 C3 component impact
List which C3 components (from `knowledge/architecture/c3-components/`)
this task touches. If a component's shape changes, its README and diagram
must be updated in the same PR.

## 3. Data model
- New tables / columns / indexes (DDL or migration filename)
- Authorization policies (read + write, per role)
- Foreign keys and cascade behaviour

## 4. API contracts
For each endpoint:
- Method + path (or command/query name for CQRS)
- Request schema (typed contract / interface)
- Response schema (success + error)
- Auth requirement (public, authenticated, role-gated)

## 5. UI contracts (if applicable)
- Pages added/modified (route paths)
- Components added (with interface signature)
- Loading, empty, and error states

## 6. Permissions matrix
| Action | Anon | Authed | Member | Admin |
|--------|------|--------|--------|-------|
| ...    | ❌   | ❌     | ✅     | ✅    |

## 7. Test plan
- Unit tests: list of pure functions / domain services to cover
- Integration tests: list of endpoints / application services
- E2E tests: list of user flows (Given/When/Then)
- Security tests: the access-control matrix above turned into negative tests

## 8. Out-of-scope risks
What we're choosing **not** to handle and why (deferred to a later task or accepted).
```

### Approval flow

1. `agent-business-analyst` writes `TASK<NNNN>-<module>-<short-title>.md` (story + acceptance criteria).
2. `agent-tech-lead` writes `TASK<NNNN>-<module>-<short-title>-spec.md` and marks `Status: Draft`.
3. Quynh reviews, asks the user for sign-off if the task crosses architectural lines.
4. `agent-tech-lead` flips status to `Approved`. Only then can `agent-software-engineer` begin TDD.

---

## TDD loop: RED → GREEN → REFACTOR

`agent-software-engineer` runs this loop **per acceptance criterion**, not per task.

### RED — write the failing test first

- Translate one acceptance criterion (or one row in the permissions matrix) into a test.
- Unit test: pure domain logic, services, utilities — no I/O.
- Integration test: endpoint or application service with real infrastructure (in-process or via test server).
- E2E test: full user flow via browser (see `rules/e2e-testing.md`).
- Run the test. **It must fail for the right reason** (not compilation error, not missing stub).

### GREEN — write the minimum code to pass

- Implement only what the failing test requires. Do not add adjacent features.
- If you find yourself writing untested code, stop and add the test first.
- Run the test. **It must pass.**
- Run the full suite (see `knowledge/stack.md` for the command). Nothing else may regress.

### REFACTOR — improve under the test guard

- Rename for clarity, extract helpers, apply SOLID (`rules/solid-principles.md`).
- Re-run tests after every refactor step.
- **No new behaviour** in this phase. If you discover a missing case, return to RED.

### Loop exit criteria

A task is ready for code review when **all** are true:

- [ ] Every acceptance criterion has at least one test.
- [ ] Every row in the SPEC permissions matrix has a positive **and** a negative test.
- [ ] Full test suite is green.
- [ ] E2E suite is green for any flow this task touched.
- [ ] Coverage meets the project threshold defined in `knowledge/constraints.md` (default: ≥ 80% on changed files, 100% on auth/permission modules).
- [ ] Self-review checklist in `agents/software-engineer.md` passed.

---

## Definition of Done (project-wide)

A task is **done** only when all of the following gates have passed:

1. **SPEC gate** — `TASK<NNNN>-<module>-<short-title>-spec.md` exists and is `Approved` (if required).
2. **TDD gate** — RED→GREEN→REFACTOR completed for every acceptance criterion.
3. **Coverage gate** — meets threshold in `knowledge/constraints.md` (hard block).
4. **Code review gate** — `agent-tech-lead` signed off.
5. **Security gate** — `agent-security-auditor` signed off (`rules/security-review.md`).
6. **QA gate** — `agent-qa` signed off (unit + E2E + checklist).
7. **CI gate** — pipeline green on the PR (`rules/ci-cd.md`).

If any gate fails, the task returns to the previous phase. Quynh tracks state in the sprint backlog.

---

## Anti-patterns

- Writing implementation before the spec exists → no shared definition of "done".
- Writing implementation before tests → tests become rationalisations of code, not specifications of intent.
- Writing tests after the fact to "hit the coverage number" → coverage without confidence.
- Spec changes mid-implementation without updating `SPEC.md` → divergence between intent and code.
- Skipping the negative tests in the permissions matrix → security regressions ship undetected.
