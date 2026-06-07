# Agent Registry

> Orchestrator (Quynh) reads this index first, then loads ONLY the agent file needed for the current task.
> Never load all agent files at once — load on demand to preserve token budget.

## Agent Index

| ID | File | Command | Role |
|----|------|---------|------|
| `agent-business-analyst` | `agents/business-analyst.md` | `/ba` | Decomposes requirements into tasks, writes acceptance criteria |
| `agent-tech-lead` | `agents/tech-lead.md` | `/techlead` | Owns SPEC.md (SDD), writes ADRs, code review gate, owns CI/CD |
| `agent-software-engineer` | `agents/software-engineer.md` | `/developer` | Implements features via TDD (red→green→refactor), follows SOLID + stack conventions |
| `agent-ux-ui-designer` | `agents/ux-ui-designer.md` | `/designer` | Design specs, visual language, component governance |
| `agent-security-auditor` | `agents/security-auditor.md` | `/security` | Security review, OWASP checklist, hard-block sign-off |
| `agent-qa` | `agents/qa.md` | `/tester` | Unit + integration + E2E tests, quality verification, sign-off |

## Process Map

The end-to-end delivery loop is documented in `rules/process.md`. Quynh follows BMAD+C; agents follow SDD+TDD inside it.

## Required Reading per Agent

Each agent **must** read its required rules before starting work. The orchestrator dispatches with this list explicit in the prompt.

| Agent | Required rules + knowledge |
|-------|---------------------------|
| `agent-business-analyst` | `rules/code-standards.md`, `rules/sdd-tdd-workflow.md` |
| `agent-tech-lead` | `rules/code-standards.md`, `rules/sdd-tdd-workflow.md`, `rules/solid-principles.md`, `rules/security-review.md`, `rules/ci-cd.md`, `rules/architecture-c4.md`, `rules/process.md` + `knowledge/stack.md` |
| `agent-software-engineer` | `rules/code-standards.md`, `rules/sdd-tdd-workflow.md`, `rules/solid-principles.md`, `rules/ux-ui-design-skill.md`, `rules/playwright-e2e.md` + `knowledge/stack.md` |
| `agent-ux-ui-designer` | `rules/ux-ui-design-skill.md`, `rules/code-standards.md` — plus Pencil MCP for `knowledge/design/*.pen` |
| `agent-security-auditor` | `rules/security-review.md`, `rules/code-standards.md` + `knowledge/stack.md` |
| `agent-qa` | `rules/sdd-tdd-workflow.md`, `rules/playwright-e2e.md`, `rules/code-standards.md`, `rules/security-review.md` + `knowledge/stack.md` |

## Project Context (agents read from `knowledge/` at the repository root)

- `knowledge/overview.md` — Product vision and scope
- `knowledge/requirements.md` — Feature and technical requirements
- `knowledge/constraints.md` — Constraints and non-negotiables
- `knowledge/stack.md` — Technology stack: language, framework, ORM, test tools, CI commands
- `knowledge/architecture/` — System architecture, C4 views, decisions
- `knowledge/design/design-system.pen` — Canonical design system (tokens + components) — Pencil MCP only
- `knowledge/design/webapp-ux.pen` — Webapp screen-level UX visualizations — Pencil MCP only

## Dependency Order

```
agent-business-analyst <-> agent-ux-ui-designer (parallel, bidirectional)
        │
        ▼
agent-tech-lead  ── writes SPEC.md + ADR before dev starts
        │
        ▼
agent-software-engineer <-> agent-ux-ui-designer (parallel, bidirectional)
        │  (TDD: red → green → refactor per acceptance criterion)
        ▼
agent-tech-lead  ── code review gate (against SPEC.md)
        │
        ▼
agent-security-auditor  ── security gate (rules/security-review.md)
        │
        ▼
agent-qa  ── coverage gate + E2E sign-off (hard block if not met)
        │
        ▼
GitHub Actions  ── CI gate (rules/ci-cd.md)
```

## Gates

| Gate | Owner | Source of truth |
|------|-------|-----------------|
| **Spec Gate** | `agent-tech-lead` | `rules/sdd-tdd-workflow.md` — SPEC.md `Approved` before dev starts |
| **Design Gate** | `agent-ux-ui-designer` | `rules/ux-ui-design-skill.md` checklist |
| **Code Review Gate** | `agent-tech-lead` | `rules/solid-principles.md`, `rules/code-standards.md`, `knowledge/stack.md` |
| **Security Gate** | `agent-security-auditor` | `rules/security-review.md` hard-block checklist |
| **Coverage Gate** | `agent-qa` | threshold in `knowledge/constraints.md` (default ≥ 80%, 100% on auth/permission modules) — hard block |
| **QA Gate** | `agent-qa` | `agents/qa.md` per-feature checklist + E2E suite |
| **CI Gate** | GitHub Actions | `rules/ci-cd.md` — lint, type-check, unit, build, integration, e2e, security |
