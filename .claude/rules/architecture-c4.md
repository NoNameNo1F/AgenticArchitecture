# Architecture — C4 Model

> Required reading for `agent-tech-lead`.
> Architecture views live in `knowledge/architecture/`.
> Simon Brown's C4 model: Context, Container, Component, Code — four zoom levels.

---

## C4 levels and their purpose

| Level | Name | Question it answers | Location | Update frequency |
|-------|------|---------------------|----------|------------------|
| **C1** | System Context | Who uses the system and what does it talk to? | `knowledge/architecture/c1-system-context/` | Rarely (major release) |
| **C2** | Container | What deployable pieces exist? (web app, DB, edge functions, queue) | `knowledge/architecture/c2-containers/` | Occasionally (infra shift) |
| **C3** | Component | What are the major building blocks inside a container? | `knowledge/architecture/c3-components/<name>/` | Per feature area, regularly |
| **C4** | Code | Classes / functions inside a component | Rarely drawn — lives in source comments | Almost never |

**C3 is the working layer.** Most sprint work lives here. C1/C2 are stable system docs. C4 is almost always skipped.

---

## Folder structure

```
knowledge/architecture/
├── README.md                          # Index + how to read this folder
├── c1-system-context/
│   └── system-context.md              # Narrative + mermaid C4Context diagram
├── c2-containers/
│   └── containers.md                  # Narrative + mermaid C4Container diagram
├── c3-components/                     # THE WORKING LAYER
│   ├── <component-name>/
│   │   ├── README.md                  # Component view: responsibility, boundaries, invariants
│   │   ├── component.mmd              # Mermaid C4Component diagram
│   │   └── decisions/                 # ADRs scoped to this component
│   │       └── NNNN-short-title.md
│   └── ...
├── c4-code/
│   └── README.md                      # Explains why this level is mostly empty
└── decisions/                         # Cross-cutting ADRs (affect 2+ components)
    └── NNNN-short-title.md
```

---

## C3 component README template

```markdown
# Component: <name>

**Container:** <which C2 container this belongs to>
**Owner:** agent-tech-lead
**Last reviewed:** YYYY-MM-DD

## Responsibility
One paragraph. What this component owns.

## Boundaries
- **Owns:** <tables, folders, modules>
- **Does NOT own:** <explicitly excluded concerns>

## Internal building blocks
See component.mmd. In words:
- <Block A> — <one-line purpose>
- <Block B> — <one-line purpose>

## How it talks to others
- <Component X> → calls <what> (in-process / HTTP / event)

## Invariants (do not break without an ADR)
1. <rule that must always hold>
2. ...

## Open questions
- (none, or list)

## Linked decisions
- decisions/NNNN-*.md

## Linked SPECs that touched this component
- sprints/sprint-N/backlog/TASK<NNNN>-<module>-<short-title>-spec.md
```

---

## ADR scope rule

> **If the decision affects only one C3 component, the ADR lives in `c3-components/<component>/decisions/`.
> If it affects two or more components, it lives in the top-level `knowledge/architecture/decisions/`.**

Numbering restarts inside each component folder. Cross-cutting ADRs keep monotonic numbering.

---

## When to update each level

### C1 / C2 (System Context / Container)
- When a new external system is integrated or removed
- When a new deployable unit is added (new service, new database, new queue)
- Reviewed at sprint-end during Compact phase

### C3 (Component)
- **When writing a SPEC.md:** cite the C3 component(s) the task touches in §2.5.6
- **When the task changes the component's shape** (new building block, new dependency, broken invariant): update the README and diagram in the **same PR**
- **When introducing a new component:** create its folder, write the README, and notify Quynh for architectural review

### C4 (Code)
- Drawn only for non-obvious algorithms or tricky state machines
- Lives as inline comments or a `.mmd` file next to the source
- Not maintained as a standing document

---

## Diagram format

All diagrams use **Mermaid** (`C4Context`, `C4Container`, `C4Component` syntax or standard `flowchart`/`sequenceDiagram`). This keeps diagrams:
- Reviewable in PRs (text diff)
- Renderable in GitHub, VS Code, and any markdown viewer
- Free from external tooling dependencies

---

## Tech Lead workflow

1. Before writing a SPEC, identify which C3 component(s) the task touches.
2. In SPEC §1 (Context), list those components.
3. In SPEC §2.5.6, note whether the component's shape changes.
4. If shape changes: update C3 README + diagram in the same PR as the code.
5. If a new cross-cutting pattern emerges: write an ADR in `knowledge/architecture/decisions/`.
6. If a new component is introduced or an existing one splits: update C2 as well.

---

## Anti-patterns

- **Diagrams that lie.** A C3 README that doesn't match the code is worse than no README. The mitigation is the same-PR rule: diagram updates are part of the implementation, not a separate "docs sweep" task.
- **Over-drawing C4.** Code-level diagrams go stale in hours. Don't create them unless the algorithm is genuinely hard to follow from source.
- **Skipping alternatives in ADRs.** Every ADR must record at least one rejected alternative. "There was no other way" signals shallow design.
