# Security Review Checklist

> Required reading for `agent-security-auditor` (primary), `agent-tech-lead`, `agent-software-engineer`.
> This is the checklist `agent-security-auditor` runs to grant or deny the **Security Gate**.
> Stack-specific tooling (dependency audit command, secret scanner) is in `knowledge/stack.md`.

---

## When to run

Always at task close. Additionally, **must** run before merging when the change touches any of:

- Authentication, session handling, password reset, OAuth callback
- Authorisation: roles, permissions, access policies
- New API endpoint or command handler
- New database table, column, or migration
- File upload, file download, or any user-controlled path
- Outbound network calls (third-party API integration)
- Secret/credential handling
- Any data from request body, query string, cookies, or headers

---

## OWASP Top 10 coverage

| OWASP | What to check in this codebase |
|-------|--------------------------------|
| A01 Broken Access Control | Authorization policies cover every action; endpoints re-check auth server-side; no client-side-only gating |
| A02 Cryptographic Failures | No custom crypto; passwords never logged; tokens never written to insecure storage; TLS-only in production |
| A03 Injection | All DB queries use parameterised statements or ORM; all input validated before use; no string concatenation into SQL, shell, or file paths |
| A04 Insecure Design | New flows have a SPEC.md; threat model included in spec when sensitive data is involved |
| A05 Security Misconfiguration | Security headers present; no permissive CORS; debug endpoints disabled in production; stack traces not exposed |
| A06 Vulnerable Components | Dependency audit clean; lock file committed; no abandoned packages with known CVEs |
| A07 ID & Auth Failures | Sessions invalidated on logout; tokens short-lived; rate limiting on auth endpoints; brute-force protection |
| A08 Software & Data Integrity | Migrations append-only and reviewed; no dynamic code evaluation from user input |
| A09 Logging & Monitoring | Errors logged server-side; no secrets in logs; auth failures audited |
| A10 SSRF | No user-supplied URLs passed to server-side HTTP clients without an allow-list |

---

## Hard-block checklist

If **any** of these is false, the security gate is denied. No exceptions.

### Secrets management
- [ ] No hardcoded API keys, tokens, passwords, or connection strings anywhere in source.
- [ ] All secrets read from environment variables or a secrets manager — never inlined.
- [ ] Secret files (`.env`, `appsettings.Development.json` with real secrets) are in `.gitignore`.
- [ ] No secret has ever been committed to git history.
- [ ] Service-level credentials (admin DB connection, internal API key) are not accessible from client-facing code paths.
- [ ] Files that use elevated credentials are server-only and not reachable from unauthenticated entry points.

### Authentication & sessions
- [ ] Every protected endpoint is protected on the **server** — not just by hiding UI elements.
- [ ] Session / auth tokens are transmitted only over TLS; cookies are `HttpOnly`, `Secure`, `SameSite=Lax` minimum.
- [ ] Logout invalidates the session/token on the server, not just clears the client cookie.
- [ ] OAuth callback validates `state` and `code` parameters before exchanging.
- [ ] Password reset tokens are single-use and time-limited.

### Authorisation
- [ ] Every new data table or resource has authorization policies covering all operations.
- [ ] Every endpoint and command handler re-checks the caller's role/ownership server-side, even if a middleware policy also blocks it (defence in depth).
- [ ] Role and permission checks use a single source of truth (e.g. `src/Permissions/` or equivalent) — not duplicated inline logic.
- [ ] The SPEC permissions matrix has a passing **negative** test for every "❌" cell.

### Input validation
- [ ] Every endpoint validates its request model **before** any domain or database call.
- [ ] URL route parameters and query string values are validated before use.
- [ ] File uploads check MIME type, size, and extension on the server.
- [ ] No string concatenation into SQL, shell commands, file paths, or external URLs.

### Output encoding
- [ ] No raw user-supplied content rendered as HTML without explicit sanitisation.
- [ ] Error responses do not include stack traces, internal paths, or database error details.
- [ ] API responses do not expose fields the caller has no permission to read.

### Data exposure
- [ ] Queries select only the columns needed — no `SELECT *` on tables with sensitive fields in externally exposed queries.
- [ ] PII (email, phone, IP address) is not written to logs.
- [ ] Auth error messages are generic — "invalid credentials", not "user not found" or "wrong password".

### Transport & headers
- [ ] HTTP security headers set: `Strict-Transport-Security`, `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin`.
- [ ] CORS policy is explicit and restrictive — no wildcard `*` in production.

### Dependencies
- [ ] Dependency audit (see `knowledge/stack.md`) reports zero high or critical advisories.
- [ ] No new dependency added without Tech Lead approval.

### Logging & monitoring
- [ ] Failed authentication attempts are logged server-side.
- [ ] Logs do not contain tokens, passwords, or full request bodies.

---

## Sign-off output

`agent-security-auditor` writes the result to `sprints/sprint-N/backlog/security-review-TASK<NNNN>.md`:

```markdown
# Security Review: TASK<NNNN>
**Reviewed by:** agent-security-auditor
**Date:** YYYY-MM-DD
**Spec:** sprints/sprint-N/backlog/TASK<NNNN>-<module>-<short-title>-spec.md

## Scope
[One-line summary]

## Checklist
[Paste the relevant sections of the hard-block checklist with [x]/[ ]]

## Findings
- [Severity] [Description] [File:line]
- ...
- (or "No issues found.")

## Outcome
[ ] APPROVED — security gate passed
[ ] REJECTED — issues above must be fixed before merge
```

A REJECTED outcome blocks the PR. The Tech Lead and Software Engineer fix the issues and request a re-review. No "advisory" findings — every finding is either fixed or formally accepted with a written justification from the user.
