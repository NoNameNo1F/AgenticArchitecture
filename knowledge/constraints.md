# Constraints

> Non-negotiable technical constraints. Agents must not violate these without an ADR and user sign-off.
> See `knowledge/stack.md` for technology choices that flow from these constraints.

---

## Platform Constraints

| Constraint | Detail |
|------------|--------|
| Runtime | .NET 8 LTS — no upgrade to preview versions without ADR |
| Language | C# 12 — no other languages in `src/` |
| Database | PostgreSQL 16 — no other data stores without ADR |
| Containerisation | All services must run in Docker — no host-level dependencies |
| Target OS | Linux containers (Alpine or Debian slim base images) |

---

## Architecture Constraints

| Constraint | Detail |
|------------|--------|
| Layering | `Api` → `Application` → `Domain` ← `Infrastructure`. No layer may import from a layer above it. |
| Domain purity | `Domain` project has zero infrastructure dependencies (no EF Core, no HTTP clients, no I/O) |
| Repository abstraction | `Domain` defines repository interfaces; `Infrastructure` implements them. Application layer consumes interfaces only. |
| No static state | No static mutable fields. All state via DI-injected services. |

Enforce these constraints automatically with ArchUnitNET tests in `tests/Architecture/`.

---

## Security Constraints

| Constraint | Detail |
|------------|--------|
| Secrets | Zero secrets in source. All credentials from environment variables or a secrets manager. |
| Auth | JWT Bearer tokens — access token expires in 15 min; refresh token in 7 days. |
| Password hashing | bcrypt with minimum work factor 12. No MD5, SHA-1, or unsalted hashes. |
| TLS | Required in staging and production. HTTP redirected to HTTPS. |
| CORS | Explicit allow-list only — no wildcard `*` in production. |
| Headers | `Strict-Transport-Security`, `X-Content-Type-Options`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin` required. |
| Input validation | FluentValidation on every command/query before any domain or database call. |
| SQL injection | Parameterised queries via EF Core only — no raw SQL string concatenation. |

---

## Testing Constraints

| Constraint | Detail |
|------------|--------|
| Coverage — general | ≥ 80% line coverage on all changed files (hard block in CI) |
| Coverage — auth/permission | 100% line coverage on files in `src/*/Authorization/` and `src/*/Permissions/` (hard block) |
| Unit tests | Must pass with no running infrastructure (no DB, no network) |
| Integration tests | Must use an isolated test database — never the development or production database |
| E2E tests | Must clean up all test data in fixture teardown |

---

## Dependency Constraints

| Constraint | Detail |
|------------|--------|
| Package audit | `dotnet list package --vulnerable` must report zero high/critical advisories |
| Approved packages | New packages require Tech Lead approval before adding to `*.csproj` |
| Lock file | `packages.lock.json` must be committed and kept up to date |
| No abandoned packages | No packages with no releases in the last 2 years without an ADR |

---

## Operational Constraints

| Constraint | Detail |
|------------|--------|
| Migrations | Append-only. Never edit a merged migration. Prefer idempotent scripts for production apply. |
| Zero-downtime deploys | Migrations must be backwards-compatible with the previous app version (expand/contract pattern) |
| Log format | JSON structured logs in production via Serilog. No unstructured string logs in new code. |
| Health checks | `/health` endpoint required; must check DB connectivity and return 200/503 |

---

## Webapp Constraints (added Sprint 3)

| Constraint | Detail |
|------------|--------|
| API key exposure | `X-Api-Key` and `BACKEND_API_KEY` must only appear in Next.js server-side Route Handler files (`webapp/app/api/**`). Never in `webapp/lib/api.ts`, component files, or any `NEXT_PUBLIC_*` env var. |
| Server-side env vars | `BACKEND_URL` and `BACKEND_API_KEY` have no `NEXT_PUBLIC_` variant. Any file that imports these must be a Route Handler (server-only). |
| CSS design tokens | All webapp components must use token utility classes defined in `tailwind.config.js` (backed by CSS custom properties in `globals.css`). No hardcoded hex colour values (`#rrggbb`, `rgb(...)`) in any `.tsx` file. Enforced by `webapp/__tests__/design-tokens.test.ts`. |
| Multipart proxy | File upload multipart bodies must be forwarded raw through the Next.js proxy using `request.body` piped directly — never re-encoded as JSON. Re-encoding corrupts the multipart boundary. |
| SSE proxy | SSE stream proxy (`GET /api/chat/sessions/{id}/stream`) must pipe `upstream.body` as a `ReadableStream` without buffering. `duplex: 'half'` applies only to proxy routes that send a streaming request body (POST with body) — not to GET routes. |
| Mock LLM provider | `SeedProvidersAsync` must always seed the Mock provider with `isDefault: false`. The Mock provider must never be set as the silent system default, regardless of whether a real API key is present. |
| Scoped service resolution at startup | Any startup seed method that requires a scoped service (e.g. `ILlmProviderRepository`) must create a scope via `services.CreateScope()`. Resolving scoped services directly from the root `IServiceProvider` is banned. |
