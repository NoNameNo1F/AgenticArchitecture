# E2E Testing Conventions

> Required reading for `agent-qa` and `agent-software-engineer` (when adding new flows).
> Stack-specific E2E tool configuration is in `knowledge/stack.md`.
> Tests live in the `e2e/` folder at the repository root.

This rule prescribes the E2E testing convention for this project. All new tests must follow it; existing tests should be migrated as they are touched.

---

## Goals

- Tests describe **user-visible behaviour**, not implementation.
- Tests are **stable**: no arbitrary waits, no brittle selectors tied to CSS or DOM structure.
- Tests are **fast**: parallel-safe, no shared global state, no sleeps.
- Tests are **debuggable**: screenshots and traces on failure, named steps.

---

## Directory structure

```
e2e/
├── fixtures/                  # Shared test setup (auth contexts, data seeding)
│   ├── auth.fixture.<ext>     # Pre-authenticated browser/client contexts per role
│   └── data.fixture.<ext>     # Per-test data factories
├── helpers/                   # Pure helper utilities (no test logic)
│   ├── db.helper.<ext>        # Database client for seeding/cleanup
│   └── session.helper.<ext>   # Session/auth sync helpers
├── pages/                     # Page Object Models (one file per page or major panel)
│   ├── login.page.<ext>
│   ├── admin.page.<ext>
│   └── dashboard.page.<ext>
├── flows/                     # User-flow specs (the actual tests)
│   ├── auth.spec.<ext>
│   ├── admin-rbac.spec.<ext>
│   └── invitation.spec.<ext>
└── README.md                  # How to run, how to debug
```

---

## Page Object Model (POM)

One class per page or major panel. The class owns:

- **Locators** — `readonly` properties using `data-testid` attributes only.
- **Navigation** — `goto()` or `navigate()` method.
- **Actions** — methods named after user intent (`signInAs(email, pw)`, `inviteUser(email)`).
- **Queries** — methods returning data the test asserts on (`getRowCount()`, `getErrorMessage()`).

**Rule:** if a test contains a raw CSS selector or XPath, it does not pass review. The selector belongs in a POM.

---

## Selectors

| Allowed | Not allowed |
|---------|-------------|
| `data-testid` attribute selectors | CSS class selectors (`.btn-primary`) |
| Accessible role selectors (`getByRole`, `aria-label`) | XPath |
| Label selectors for form inputs | Text selectors tied to copy that changes |

Add a `data-testid` to every element a test needs to interact with. Test IDs are part of the component's public contract — they survive style and markup refactors.

Naming: `data-testid="<feature>-<element>"`, kebab-case. Example: `user-table-row`, `invite-modal-submit`.

---

## Fixtures

Use the test framework's fixture / setup mechanism to provide pre-authenticated contexts and seeded data. Tests must never call the database admin API directly — that belongs in fixtures and helpers.

```
// Pattern: fixture provides an authenticated session for a given role
// Test uses the fixture directly — no manual login in the spec body
test("admin can access /admin", async ({ page, adminUser }) => { ... });
```

---

## Waits and stability

- **Never** use arbitrary time-based waits (`sleep`, `waitForTimeout`, `Thread.Sleep`). They are banned.
- Use assertion-based waiting: assert that an element is visible — the framework retries until the timeout.
- Wait for a specific network response when an action triggers an API call.
- Wait for navigation / load state after page transitions only when assertions require it.

---

## Test structure (Given / When / Then)

Each test maps 1:1 to one acceptance criterion or one row of the SPEC permissions matrix.

```
test("non-admin sees access-denied on /admin")
  // Given: a logged-in member (via fixture)
  // When: they navigate to /admin
  // Then: they see the access-denied element
```

Use named steps for multi-phase tests — it makes traces readable.

---

## Cleanup and isolation

- Every test cleans up the data it created. Use fixture teardown, not shared `afterAll`.
- No test depends on another test's state. Tests must pass when run in isolation **and** in random order.
- Keep individual tests fast (< 30 s) so the total suite stays within the budget defined in `knowledge/constraints.md`.

---

## Debugging artefacts

Configure in the E2E tool's config file:

- Trace recording on first retry — full timeline + DOM snapshots on failure.
- Screenshot on failure.
- HTML reporter — open after the run to inspect failures.

For local debugging: use the inspector / UI mode provided by the E2E tool (see `knowledge/stack.md`).

---

## Sign-off checklist (QA uses this)

- [ ] Every new test uses the auth fixture — no manual login flows in spec files.
- [ ] Every selector is a `data-testid` — no CSS, no XPath.
- [ ] No arbitrary time-based waits.
- [ ] Test name describes user-visible behaviour, not implementation.
- [ ] Test cleans up its own data.
- [ ] Test passes in isolation **and** as part of the full E2E suite.
- [ ] Both positive and negative cases exist for any permission or role change.
