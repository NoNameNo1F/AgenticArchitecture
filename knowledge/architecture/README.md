# Architecture

> This folder contains the C4 architecture views for the project.
> Read `rules/architecture-c4.md` for the conventions used here.
> Updated by `agent-tech-lead` as the system evolves.

---

## How to read this folder

| Folder / File | C4 Level | Question it answers |
|---------------|----------|---------------------|
| `c1-system-context/system-context.md` | C1 — Context | Who uses the system and what external systems does it talk to? |
| `c2-containers/containers.md` | C2 — Container | What deployable pieces exist? (API, DB, worker, etc.) |
| `c3-components/<name>/` | C3 — Component | What are the major building blocks inside each container? |
| `decisions/` | Cross-cutting ADRs | Architecture decisions that affect two or more components |

**C3 is the working layer.** Most sprint work touches a C3 component. C1/C2 are stable system docs.

---

## Current containers (C2 summary)

| Container | Technology | Purpose |
|-----------|-----------|---------|
| _API_ | _ASP.NET Core 8_ | _HTTP API — handles all client requests_ |
| _Database_ | _PostgreSQL 16_ | _Primary data store_ |
| _[Add more as the system grows]_ | | |

---

## Cross-cutting ADRs

| ADR | Title | Status |
|-----|-------|--------|
| _001_ | _[e.g. Use JWT Bearer for authentication]_ | _Accepted_ |

---

## How to update

- **New feature touching an existing component:** update `c3-components/<name>/README.md` and `component.mmd` in the same PR as the code.
- **New component:** create `c3-components/<new-name>/` with `README.md` and `component.mmd`, and notify Quynh for review.
- **Cross-cutting decision:** write an ADR in `decisions/NNNN-short-title.md`.
- **New container (service, DB, queue):** update `c2-containers/containers.md`.
