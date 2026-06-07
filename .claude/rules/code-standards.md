# Code Standards

> Technology-specific conventions (language, framework, test runner, ORM) are defined in `knowledge/stack.md`.
> Read `knowledge/stack.md` before applying this file. These are the universal principles; the stack file is the implementation detail.

---

## Folder Structure

Read `knowledge/architecture/` for the project-specific folder structure. Follow these general principles:

- Separate concerns: API layer, domain/business logic, data access, shared utilities, types/contracts
- Group by feature or module, not by file type
- Keep data access logic isolated from business logic and API handlers
- Co-locate related files (handler + tests + types for the same module)
- Never let a layer reach into a layer above it (no data access in API handlers that bypasses the domain)

---

## Naming Conventions

| Category | Convention | Example |
|----------|-----------|---------|
| Classes / Records | PascalCase | `UserProfile`, `OrderService` |
| Interfaces | PascalCase, `I` prefix (if stack convention) | `IUserRepository` |
| Methods / Functions | PascalCase (C#) or camelCase — follow stack convention | `GetUserById`, `formatDate` |
| Private fields | camelCase, `_` prefix (C#) | `_userRepository` |
| Constants | SCREAMING_SNAKE_CASE | `MAX_FILE_SIZE` |
| Environment variables | SCREAMING_SNAKE_CASE | `API_BASE_URL` |
| DB columns | snake_case | `created_at`, `user_id` |
| DB tables | snake_case, plural | `users`, `order_items` |
| Folders / projects | kebab-case | `user-management/`, `order-processing/` |
| Test files | `<Unit>.Tests` or `<Unit>.test.<ext>` — follow stack convention | `UserService.Tests`, `userService.test.ts` |

---

## Data Access Rules

- Isolate all data access in a dedicated repository or data-access layer — never inline queries in API handlers or domain services
- Each repository / data module groups operations for one aggregate or entity
- Server-side enforcement of access controls — never trust client-supplied identity or role claims without server-side verification
- Use parameterised queries or an ORM — never concatenate user input into SQL or command strings

---

## API / Endpoint Rules

- No business logic in API handler/controller files — they orchestrate: validate input → call domain → return result
- Input validated before any domain call (use the validation library defined in `knowledge/stack.md`)
- Return typed response objects — no anonymous objects or untyped dictionaries in public contracts
- Errors return a consistent envelope: `{ type, title, status, detail }` — no raw exceptions exposed to callers
- Auth checked at the handler boundary; domain layer trusts what the handler passes in

---

## Domain / Business Logic Rules

- Business rules live in domain services or domain entities — not in handlers, not in repositories
- Domain objects do not depend on infrastructure (no database clients, no HTTP clients inside domain classes)
- Prefer immutable value objects for domain concepts that have no identity (Money, DateRange, Email)
- Side effects (sending email, writing audit log) belong in application services, not domain entities

---

## Test Code Rules

- Tests are first-class code — same naming, readability, and structure standards as production code
- No magic literals in tests — use named constants or builders
- One logical assertion per test (multiple `Assert` lines are fine if they verify one concept)
- Arrange / Act / Assert structure — clearly separated, no interleaving
- Test names describe behaviour: `<Method>_<Scenario>_<ExpectedResult>`

---

## Import / Dependency Order

Follow the convention in `knowledge/stack.md`. General principle:

1. Framework / runtime imports
2. Third-party library imports
3. Internal shared libraries / packages
4. Feature-local modules
5. Types / contracts (if separated)

No circular dependencies across module/project boundaries.

---

## What NOT to do

- No business logic in API handlers or data access classes
- No direct database access from UI or API handler code that bypasses the domain layer
- No hardcoded secrets, connection strings, or environment-specific values in source
- No unhandled exceptions silently swallowed (`catch {}` with no action)
- No commented-out code committed — delete it; git history is the record
