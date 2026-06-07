# Technology Stack

> This is the authoritative technology reference for all agents.
> Rules in `.claude/rules/` are technology-agnostic; this file provides the project-specific implementation details.
> Update this file whenever a toolchain decision changes. Write an ADR in `knowledge/architecture/decisions/` for any significant change.

---

## Platform

| Concern | Choice |
|---------|--------|
| Runtime | .NET 8 |
| Language | C# 12 |
| API style | ASP.NET Core Web API — Minimal APIs (preferred) or MVC Controllers |
| ORM | Entity Framework Core 8 |
| Database | PostgreSQL 16 (via Npgsql provider) |
| Authentication | ASP.NET Core Identity + JWT Bearer tokens |
| Input validation | FluentValidation |
| Logging | Serilog (structured logging, JSON output in production) |
| API documentation | Swagger / OpenAPI via Swashbuckle |
| Containerisation | Docker + Docker Compose |

---

## Project Structure

```
src/
├── Api/                        ← ASP.NET Core entry point (Program.cs, endpoints, middleware)
├── Application/                ← Application services, commands, queries, DTOs
├── Domain/                     ← Domain entities, value objects, domain services, interfaces
├── Infrastructure/             ← EF Core DbContext, repositories, external integrations
└── Shared/                     ← Cross-cutting utilities, result types, extensions

tests/
├── Unit/                       ← xUnit unit tests (no I/O)
├── Integration/                ← xUnit integration tests (WebApplicationFactory + real DB)
└── Architecture/               ← ArchUnitNET layer dependency tests

e2e/                            ← Playwright .NET E2E tests
```

---

## Naming Conventions (C#-specific)

| Category | Convention | Example |
|----------|-----------|---------|
| Classes, Records, Interfaces | PascalCase | `UserService`, `IUserRepository` |
| Interfaces | `I` prefix | `IOrderRepository` |
| Private fields | `_camelCase` | `_dbContext` |
| Constants | PascalCase inside class, SCREAMING_SNAKE_CASE for public consts | `MaxRetryCount`, `MAX_FILE_SIZE` |
| Async methods | `Async` suffix | `GetUserByIdAsync` |
| Test classes | `<Subject>Tests` | `UserServiceTests` |
| Test methods | `<Method>_<Scenario>_<Expected>` | `CreateUser_WhenEmailDuplicate_ThrowsConflict` |

---

## Test Tools and Commands

| Tool | Purpose |
|------|---------|
| xUnit | Unit and integration test runner |
| Moq | Mocking in unit tests |
| FluentAssertions | Readable assertions |
| WebApplicationFactory | In-process integration test server |
| Respawn | Database reset between integration tests |
| Playwright for .NET | E2E browser automation |
| coverlet | Code coverage collection |

### Local test commands

```bash
# Run all unit tests
dotnet test tests/Unit

# Run all integration tests (requires running database)
dotnet test tests/Integration

# Run with coverage
dotnet test tests/Unit --collect:"XPlat Code Coverage"

# Generate coverage report (requires reportgenerator tool)
reportgenerator -reports:"**/coverage.cobertura.xml" -targetdir:"coverage-report" -reporttypes:Html

# Run E2E tests
dotnet test e2e

# E2E with Playwright UI mode (local debugging)
PWDEBUG=1 dotnet test e2e
```

---

## Build and Lint Commands

```bash
# Restore dependencies
dotnet restore

# Build
dotnet build --no-restore

# Publish release artifact
dotnet publish src/Api -c Release -o publish/

# Run the API locally
dotnet run --project src/Api

# Format check (must pass in CI)
dotnet format --verify-no-changes

# Roslyn analyzer check (warnings as errors in CI)
dotnet build -p:TreatWarningsAsErrors=true
```

---

## Database Migrations (EF Core)

```bash
# Add a new migration
dotnet ef migrations add <MigrationName> --project src/Infrastructure --startup-project src/Api

# Apply migrations to dev database
dotnet ef database update --project src/Infrastructure --startup-project src/Api

# Generate SQL script for production (apply manually or via CI)
dotnet ef migrations script --idempotent --project src/Infrastructure --startup-project src/Api -o migrations.sql
```

Migration conventions:
- One migration per logical change. Never bundle unrelated DDL.
- Migrations are append-only — never edit a merged migration; add a new one.
- Every new table must have an authorization policy applied in the same migration or the same PR.

---

## Security Conventions (stack-specific)

- JWT secrets read from `IConfiguration` / environment variables — never hardcoded.
- `appsettings.Development.json` must not contain real secrets — use `dotnet user-secrets` locally.
- `appsettings.Production.json` must not contain any secrets — use environment variables or Azure Key Vault / AWS Secrets Manager.
- Authorization policies defined in `src/Api/Authorization/` and registered in `Program.cs`.
- `[Authorize(Policy = "...")]` on all protected endpoints — no implicit anonymous access.
- Service-level credentials (e.g. admin DB connection) must only appear in `Infrastructure` layer classes annotated with comments explaining why elevated access is needed.

---

## Dependency Audit

```bash
# Check for known vulnerabilities
dotnet list package --vulnerable --include-transitive

# CI equivalent (fails on any vulnerability)
dotnet list package --vulnerable --include-transitive 2>&1 | grep -i "has the following vulnerable packages" && exit 1 || exit 0
```

---

## Docker

```dockerfile
# Multi-stage build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish src/Api -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Api.dll"]
```

```yaml
# docker-compose.yml (local dev)
services:
  api:
    build: .
    ports: ["5000:8080"]
    environment:
      - ConnectionStrings__Default=Host=db;Database=appdb;Username=app;Password=secret
    depends_on: [db]
  db:
    image: postgres:16
    environment:
      POSTGRES_DB: appdb
      POSTGRES_USER: app
      POSTGRES_PASSWORD: secret
    ports: ["5432:5432"]
```

---

## CI Pipeline Commands (GitHub Actions)

See `rules/ci-cd.md` for pipeline structure. The specific commands per step:

| Step | Command |
|------|---------|
| Restore | `dotnet restore` |
| Lint / format | `dotnet format --verify-no-changes` |
| Type-check / build | `dotnet build -p:TreatWarningsAsErrors=true --no-restore` |
| Unit tests + coverage | `dotnet test tests/Unit --collect:"XPlat Code Coverage" --no-build` |
| Integration tests | `dotnet test tests/Integration --no-build` |
| Publish | `dotnet publish src/Api -c Release -o publish/` |
| E2E | `dotnet test e2e --no-build` |
| Dependency audit | `dotnet list package --vulnerable --include-transitive` |
| Secret scan | `gitleaks detect --no-git -v` |
