# CI/CD — GitHub Actions

> Required reading for `agent-tech-lead` (owns the pipeline) and `agent-software-engineer` (must keep it green).
> Workflows live in `.github/workflows/` at the repository root.
> Stack-specific commands (build tool, test runner, linter, package audit) are in `knowledge/stack.md`.

The CI pipeline is the **automated** half of the Definition of Done. Every gate in `rules/sdd-tdd-workflow.md` that can be machine-checked is enforced here. Local sign-offs from `agent-tech-lead`, `agent-security-auditor`, and `agent-qa` cover the rest.

---

## Pipeline overview

```
PR opened/updated  →  ci.yml
                       ├─ install        (restore dependencies)
                       ├─ lint           (static analysis / style)
                       ├─ typecheck      (compiler / type verification)
                       ├─ unit           (unit tests + coverage)
                       ├─ build          (compile / publish artifact)
                       ├─ integration    (integration tests against real infra)
                       ├─ e2e            (browser E2E tests)
                       └─ security       (dependency audit + secret scan)
                          └─ all green → mergeable
                          └─ any red    → blocked
```

### Concurrency

- Cancel in-progress runs on the same branch when a new commit lands.
- `concurrency: { group: ci-${{ github.ref }}, cancel-in-progress: true }`.

### Caching

- Cache restored dependencies keyed on the lock file hash so installs are skipped when deps haven't changed.
- Cache build output keyed on source hash to skip redundant compilations.
- See `knowledge/stack.md` for the specific cache paths for this project's toolchain.

### Required artefacts on failure

Every job uploads its artefacts on failure:
- `unit`: coverage report
- `build`: build log
- `integration`: test output + logs
- `e2e`: browser test HTML report + traces
- `security`: audit JSON + secret-scan report

---

## Workflow files

| File | Trigger | Purpose |
|------|---------|---------|
| `ci.yml` | `pull_request`, `push: [main, dev]` | Lint, typecheck, unit, build, integration, e2e, security |
| `deploy-preview.yml` | `pull_request` | Preview environment deploy (enable when environment linked) |
| `deploy-production.yml` | `push: main` | Production deploy (enable when environment linked) |
| `codeql.yml` | `pull_request`, weekly cron | GitHub CodeQL static analysis |

> Deploy workflows are committed in disabled form (`if: false`). Enable by configuring the required secrets and removing the guard.

---

## Required secrets (GitHub repo → Settings → Secrets and variables → Actions)

| Name | Used by | Notes |
|------|---------|-------|
| `DATABASE_CONNECTION_STRING` | integration, e2e | Test database — isolated from production |
| `APP_SECRET_KEY` | unit, integration, build | Application signing/encryption key |
| Any third-party API keys | relevant jobs | **Repository secrets only** — never hardcoded |

See `knowledge/constraints.md` for the full list of required environment variables for this project.

---

## Branch protection (configure in repo settings)

Apply to `main` and `dev`:

- ✅ Require a pull request before merging
- ✅ Require approvals: 1
- ✅ Dismiss stale approvals on new commits
- ✅ Require status checks to pass before merging:
  - `lint`
  - `typecheck`
  - `unit`
  - `build`
  - `integration`
  - `e2e`
  - `security`
- ✅ Require branches to be up to date before merging
- ✅ Require linear history
- ✅ Require conversation resolution before merging
- ✅ Do not allow bypassing the above (admins included)

---

## PR rules

- PR title: `TASK<NNNN> — <module> - <imperative summary>` (e.g. `TASK0021 — auth - Add admin invitation flow`).
- PR body **must** include:
  - Link to the task file
  - Link to the SPEC.md (if one exists)
  - Test plan (same as SPEC.md, with checkboxes ticked)
  - Coverage delta from CI summary
- One PR = one task. Stacked PRs allowed if there's a hard dependency.
- Squash merge only. The PR title becomes the commit message.
- The author **may not** approve their own PR. The Tech Lead approves.

---

## Coverage gate

- The unit job runs with coverage reporting enabled (see `knowledge/stack.md` for the command).
- A coverage check script reads the report and fails the job if any **changed file** has line coverage below the threshold in `knowledge/constraints.md` (default: 80%).
- Auth and permission modules require **100%** line coverage — enforced by the same script.

---

## Security gate (automated portion)

The `security` job runs:

1. **Dependency audit** — fail on high or critical advisories (command in `knowledge/stack.md`).
2. **Secret scan** — `gitleaks detect --no-git -v` — fail on any committed secret pattern.
3. **Credential path guard** — grep for elevated credential identifiers in source files that should never contain them; fail if found.

The **manual** portion of the security gate (`agent-security-auditor` review) is recorded in the PR as a required checkbox in the PR template.

---

## Local parity

Every CI command must be runnable locally with the exact same arguments. See `knowledge/stack.md` for the local equivalents of each CI step.

If a developer cannot reproduce a CI failure locally, the pipeline is broken — fix the pipeline, not the code.

---

## When the pipeline fails

1. Read the failing job log first. Do not retry blindly.
2. Reproduce locally with the same command.
3. Fix the root cause. Pushing "ci: retry" commits is banned.
4. If the failure is in flaky infrastructure (database timeout, external API outage), open an issue and add a targeted retry to that specific job — never disable the gate.
