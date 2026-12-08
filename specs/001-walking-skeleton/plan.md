# Implementation Plan: Walking Skeleton

**Branch**: `001-walking-skeleton` | **Date**: 2026-12-08 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `/specs/001-walking-skeleton/spec.md`

## Summary

Create `Wallet.sln` at the repository root with the four layer projects from the brief
(`Wallet.Domain`, `Wallet.Application`, `Wallet.Infrastructure`, `Wallet.Api`) and the two test
projects (`Wallet.Domain.Tests`, `Wallet.Api.IntegrationTests`). The API exposes two root-level
health probes built on ASP.NET Core health checks:

- `GET /health/live` runs no checks and answers 200 whenever the process serves requests (FR-001).
- `GET /health/ready` runs an EF Core connectivity check against PostgreSQL through an empty
  `WalletDbContext` and answers 200 or 503 with the plain status body only (FR-002, FR-003).

The connection string comes from `ConnectionStrings:Wallet`. It is bound to typed options, can be
overridden by environment variables, and is validated at startup, so a missing or empty value
stops the host (FR-004, FR-008). Integration tests run the real host through
`WebApplicationFactory<Program>` against a PostgreSQL container that Testcontainers starts and
disposes (FR-007). Architecture tests pin the project-reference graph and Domain's freedom from
frameworks (FR-005, FR-006).

## Technical Context

**Language/Version**: C# on .NET 10 (`net10.0`). Local SDK 10.0.115; CI `actions/setup-dotnet` 10.0.x.

**Primary Dependencies**: ASP.NET Core Minimal APIs and health checks (shared framework), EF Core 10
with the Npgsql provider. Full NuGet list with purposes is below.

**Storage**: PostgreSQL. This feature creates no tables and no migrations; it only checks connectivity.

**Testing**: xUnit v3 (VSTest mode), `Microsoft.AspNetCore.Mvc.Testing`, Testcontainers for PostgreSQL.

**Target Platform**: Linux container (later ECS on Fargate). CI runs on ubuntu-latest with Docker.

**Project Type**: Web service (REST API, no frontend).

**Performance Goals**: Full test suite, including container start and disposal, under 2 minutes (SC-004).

**Constraints**: Build with warnings treated as errors (US3 AS1). Classic `.sln` format (the CI
detects `*.sln`, and the implementer's write scope is `Wallet.sln`). Packages stay on 10.x:
11.0.0 versions now exist but target .NET 11.

**Scale/Scope**: 6 projects, 2 endpoints, 6 production `.cs` files and 13 test `.cs` files (see Project Structure).

### NuGet packages (all versions central in `Directory.Packages.props`)

| Package | Version | Used by | Purpose |
|---|---|---|---|
| `Npgsql.EntityFrameworkCore.PostgreSQL` | 10.0.4 | Wallet.Infrastructure | EF Core provider for PostgreSQL (Constraints: "PostgreSQL through EF Core"); backs `WalletDbContext`. Only 10.x targets net10.0. |
| `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore` | 10.0.15 | Wallet.Infrastructure | `AddDbContextCheck<TContext>()`: the readiness check. It calls `Database.CanConnectAsync()`, which in EFCore.PG makes a real `SELECT 1` round trip, so a stale pooled connection cannot report healthy. |
| `Microsoft.Extensions.Configuration.Abstractions` | 10.0.15 | Wallet.Infrastructure | `IConfiguration.GetConnectionString` to populate `DatabaseOptions`. |
| `Microsoft.Extensions.Options` | 10.0.15 | Wallet.Infrastructure | `OptionsBuilder<T>`, `IValidateOptions<T>`, `ValidateOnStart` (Principle VI). |
| `Microsoft.NET.Test.Sdk` | 18.12.0 | both test projects | VSTest host required by `dotnet test` in VSTest mode. |
| `xunit.v3.mtp-off` | 4.0.4 | both test projects | xUnit v3 with Microsoft.Testing.Platform disabled. On the .NET 10 SDK, `dotnet test` in VSTest mode rejects MTP-enabled projects, and `ci.yml` uses the VSTest `--logger trx` syntax. |
| `xunit.runner.visualstudio` | 4.0.2 | both test projects | VSTest adapter for xUnit v3. |
| `Microsoft.AspNetCore.Mvc.Testing` | 10.0.15 | Wallet.Api.IntegrationTests | `WebApplicationFactory<Program>` runs the real host in-process. |
| `Testcontainers.PostgreSql` | 4.17.0 | Wallet.Api.IntegrationTests | Starts and disposes a real PostgreSQL container per test run (Principle III, FR-007). |

`Wallet.Api` and `Wallet.Domain` need no packages (health checks ship in `Microsoft.AspNetCore.App`).
No assertion library: xUnit `Assert` is enough, and FluentAssertions 8 has a commercial licence.
No `Microsoft.Extensions.TimeProvider.Testing`: nothing in this feature depends on time.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle / rule | Status | How the plan satisfies it |
|---|---|---|
| I. Money Integrity | N/A | No money operation, balance, ledger or idempotent endpoint in this feature. Health probes do not move money and need no `Idempotency-Key` (spec Edge Cases). |
| II. Dependencies point inward | PASS with deviation | Domain → nothing; Application → Domain; Infrastructure → Application; Api → Application. **Api also references Infrastructure, only as the composition root** (`AddInfrastructure()` in `Program.cs`). See Complexity Tracking #1. Enforced by `ProjectReferenceTests` (T007). |
| II. Domain references no framework or I/O | PASS | `Wallet.Domain.csproj` has no Package, Project or Framework references. `DomainDependencyTests` (T006) and `ProjectReferenceTests` (T007) enforce this, along with the `scan-cs` hook. |
| II. Business rules in domain / SOLID / one public type per file | PASS | No business rules exist yet. Every planned public type has its own file (see Project Structure). DI goes through `AddInfrastructure` and `IValidateOptions<T>`. |
| III. Tests against real infrastructure | PASS | Readiness and startup tests run the real host against PostgreSQL 17 in Testcontainers. No in-memory provider, SQLite or mocked `DbContext`. |
| III. Every business rule has boundary tests | N/A | No business rules. Configuration boundaries (null, empty, whitespace) are tested (T015). |
| III. Concurrency tests for money operations | N/A | No money operations. |
| III. Controlled clock for time-dependent behaviour | N/A | Nothing depends on time. The outage test awaits `StopAsync()` and does not sleep. |
| IV. Production-grade, English, no stubs or swallowed exceptions | PASS | `Wallet.Application` has no source files yet. That is an empty layer required by FR-005, not a stub standing in for behaviour. `WalletDbContext` has no entity sets yet, but it does real work (readiness connectivity), and the next feature adds entities and the first migration. Health-check exceptions are handled by the framework and reported as Unhealthy, not swallowed. |
| V. `/api/v1` prefix, ProblemDetails errors | PASS with deviation | Health probes sit at the root (`/health/live`, `/health/ready`) as the brief's endpoint table and AWS section require. A 503 from readiness returns the plain `Unhealthy` body, not ProblemDetails. See Complexity Tracking #2. |
| V. Errors expose no internals | PASS | The default health response writer emits only `Healthy`/`Unhealthy`. The detailed JSON writer is forbidden. T014 asserts the 503 body contains no host, `Host=`, `Npgsql` or exception text. |
| V. OpenAPI matches the contract | N/A | OpenAPI is out of scope (spec Assumptions). Probes will be excluded from the API description when OpenAPI arrives. |
| VI. UTC through `TimeProvider` | N/A | Nothing reads time. No `TimeProvider` registration is planned, because it would be unused code (Principle VII). |
| VI. Typed options, env-var override, invalid config stops startup | PASS | `DatabaseOptions` is populated from `ConnectionStrings:Wallet`, validated by `DatabaseOptionsValidator` and checked with `ValidateOnStart` (T017, T018). Env-var override (`ConnectionStrings__Wallet`) is tested in T016. |
| VI. No magic numbers / no secrets committed | PASS | Route paths and the connection-string name are named constants. `appsettings.json` contains no connection string, and T008 guards this. |
| VII. Separate cleanup and refactor commits, no behaviour change | PASS | T021/T022 (remove unused code, commit 1) and T023/T024 (refactor duplication, commit 2). |
| Constraints: EF Core; raw SQL only for locking reads | PASS | No raw SQL. Connectivity goes through EF Core `CanConnectAsync`. |
| Constraints: migrations immutable | PASS | No migrations exist or are created. |
| Workflow: feature branch, Spec Kit | PASS | Branch `001-walking-skeleton`, spec → plan → tasks. |

**Gate result (pre-research)**: PASS. Two deviations are justified below.
**Gate result (post-design)**: PASS. Phase 1 artifacts add no new deviation.

### Workflow deviations (from the agent workflow rules, not the constitution)

1. **Scaffolding precedes the first [TEST] group.** A test project cannot be restored until
   `Directory.Packages.props` lists its package versions, and cannot compile until the projects
   it references exist. So Phase 1 (T002–T005) creates the root props files, the solution and
   four *bare* src projects, with no project references and no endpoints. This scaffolding has no
   behaviour. The layer references themselves are added only after the architecture test that
   requires them is red (T007 → T010).
2. **Guard tests that are green on first run.** `DomainDependencyTests` (T006),
   `CommittedConfigurationTests` (T008) and the `/health/other` → 404 case in T012 protect
   properties that the scaffolding already satisfies. They are regression guards. The test-writer
   records that they pass on first run instead of producing a red phase. All other tests in this
   plan start red.
3. **Closing tasks are split by write scope.** "Remove unused code" is T021 (src, implementer)
   plus T022 (tests, test-writer), committed together as one commit. "Refactor duplication" is
   T023 plus T024, committed together as a second commit.

## Project Structure

### Documentation (this feature)

```text
specs/001-walking-skeleton/
├── spec.md
├── plan.md              # This file
├── research.md          # Phase 0
├── data-model.md        # Phase 1 (no entities; configuration and probe states)
├── quickstart.md        # Phase 1
├── contracts/
│   └── health-endpoints.md
├── checklists/requirements.md
└── tasks.md             # Phase 2 (speckit-tasks)
```

### Source Code (repository root)

```text
.gitignore                                   # main session (no agent may write it)
Directory.Build.props                        # implementer
Directory.Packages.props                     # implementer
Wallet.sln                                   # implementer (classic .sln format)
src/
├── Wallet.Domain/
│   └── Wallet.Domain.csproj                 # no references of any kind
├── Wallet.Application/
│   └── Wallet.Application.csproj            # → Wallet.Domain
├── Wallet.Infrastructure/
│   ├── Wallet.Infrastructure.csproj         # → Wallet.Application; EF Core/Npgsql/health-check packages
│   ├── InfrastructureServiceCollectionExtensions.cs
│   └── Persistence/
│       ├── DatabaseOptions.cs
│       ├── DatabaseOptionsValidator.cs
│       └── WalletDbContext.cs
└── Wallet.Api/
    ├── Wallet.Api.csproj                    # Sdk.Web; → Wallet.Application, Wallet.Infrastructure
    ├── Program.cs
    ├── appsettings.json                     # Logging, AllowedHosts; NO ConnectionStrings
    └── Health/
        └── HealthCheckEndpoints.cs
tests/
├── Wallet.Domain.Tests/
│   ├── Wallet.Domain.Tests.csproj           # → Wallet.Domain
│   └── Architecture/
│       └── DomainDependencyTests.cs
└── Wallet.Api.IntegrationTests/
    ├── Wallet.Api.IntegrationTests.csproj   # → Wallet.Api
    ├── AssemblyFixtures.cs                  # registers PostgreSqlContainerFixture as an assembly fixture
    ├── Architecture/
    │   ├── RepositoryRoot.cs
    │   ├── ProjectReferenceTests.cs
    │   └── CommittedConfigurationTests.cs
    ├── Support/
    │   ├── PostgreSqlContainerFixture.cs
    │   ├── WalletApiFactory.cs
    │   └── UnreachableDatabase.cs
    ├── Health/
    │   ├── LivenessTests.cs
    │   └── ReadinessTests.cs
    └── Configuration/
        ├── DatabaseConfigurationTests.cs
        ├── EnvironmentVariableCollection.cs
        └── EnvironmentVariableConfigurationTests.cs
```

**Structure Decision**: This is the layout from `docs/product_brief.md` ("Architecture and
deployment"). `tests/load/`, `deploy/`, `docker-compose.yml` and `README.md` belong to later
features (spec Assumptions: out of scope). Six projects cover every later feature, so the next
feature needs no new project (SC-005).

### Design signatures (signatures only; bodies are the implementer's)

```text
src/Wallet.Infrastructure/Persistence/DatabaseOptions.cs
  public sealed class DatabaseOptions
    public const string ConnectionStringName = "Wallet";        // → key ConnectionStrings:Wallet
    public string? ConnectionString { get; set; }

src/Wallet.Infrastructure/Persistence/DatabaseOptionsValidator.cs
  public sealed class DatabaseOptionsValidator : IValidateOptions<DatabaseOptions>
    public ValidateOptionsResult Validate(string? name, DatabaseOptions options)
    // fails on null/empty/whitespace; message names "ConnectionStrings:Wallet"; never echoes the value

src/Wallet.Infrastructure/Persistence/WalletDbContext.cs
  public sealed class WalletDbContext : DbContext
    public WalletDbContext(DbContextOptions<WalletDbContext> options)
    // no DbSet yet; entities and the first migration arrive with "create account"

src/Wallet.Infrastructure/InfrastructureServiceCollectionExtensions.cs
  public static class InfrastructureServiceCollectionExtensions
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    // options populated lazily from IConfiguration (never read eagerly in Program.cs),
    // validator + ValidateOnStart, AddDbContext<WalletDbContext> with UseNpgsql(options value),
    // AddHealthChecks().AddDbContextCheck<WalletDbContext>(name: <named constant, value "database">)

src/Wallet.Api/Health/HealthCheckEndpoints.cs
  public static class HealthCheckEndpoints
    public const string LivenessPath = "/health/live";
    public const string ReadinessPath = "/health/ready";
    public static IEndpointRouteBuilder MapHealthCheckEndpoints(this IEndpointRouteBuilder endpoints)
    // live: Predicate excludes every check; ready: Predicate includes every check;
    // default ResultStatusCodes (Healthy 200, Degraded 200, Unhealthy 503); default plain-text writer
```

`Program.cs` uses top-level statements. ASP.NET Core 10 generates `public partial class Program`
for `WebApplicationFactory<Program>`. If that generator is not active, the fallback is an explicit
`public partial class Program;` declaration in `Program.cs` (see research.md R7).

### Test design notes for the test-writer

- Tests trace to FR-xxx/SC-xxx rather than BR-xx because no business rule applies. Use
  `[Trait("Requirement", "FR-00x")]`.
- One PostgreSQL container per test assembly (`[assembly: AssemblyFixture(typeof(PostgreSqlContainerFixture))]`),
  image `postgres:17-alpine` held in a named constant. Use the `PostgreSqlBuilder` constructor
  that takes the image. The parameterless one is obsolete in recent 4.x releases, and warnings
  are errors.
- `WalletApiFactory` must support three modes: (a) override `ConnectionStrings:Wallet` with a
  given value, (b) override it with null, empty or whitespace (FR-004 cases), and (c) apply no
  override, so environment variables decide (FR-008).
- Unreachable database: `UnreachableDatabase.ConnectionString` uses host `db.invalid`. RFC 6761
  reserves `.invalid`, so it never resolves.
- Runtime outage (T014c) uses a **dedicated** `PostgreSqlContainerFixture` instance, not the
  shared one: 200, then `await StopAsync()`, then 503. No sleeps or polling.
- The env-var test (T016) mutates process environment, so it lives in a collection with
  `DisableParallelization = true` and restores the previous value on dispose.
- Before T011 adds the test projects to `Wallet.sln`, run them by project path:
  `dotnet test tests/<Project>/<Project>.csproj`.

## Decisions (user, 2026-12-08)

1. Complexity Tracking #1 accepted: `Wallet.Api` references `Wallet.Infrastructure` only as the
   composition root. Constitution amended to 1.0.1 (PATCH) to state this in Principle II.
2. Complexity Tracking #2 accepted: probes at `/health/live` and `/health/ready`, outside
   `/api/v1`, with plain `Healthy`/`Unhealthy` bodies.
3. No readiness recovery test (503 → 200) in this feature: accepted known gap, no Toxiproxy.
4. Connection string key `ConnectionStrings:Wallet` (env `ConnectionStrings__Wallet`).
5. Test image `postgres:17-alpine`; RDS must use PostgreSQL 17 when it is provisioned.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| #1 `Wallet.Api` → `Wallet.Infrastructure` project reference (Principle II lists only Api → Application → Domain and Infrastructure → Application) | The host is the composition root: `Program.cs` must call `AddInfrastructure()` to register `WalletDbContext`, the readiness check and the options. Endpoints and future handlers must still depend only on Application abstractions. | A separate composition-root project adds a 7th project and contradicts the brief's layout (FR-005/FR-006). Reflection-based plugin loading hides the dependency instead of removing it. |
| #2 Health probes outside `/api/v1`, and 503 without a ProblemDetails body (Principle V) | The brief's endpoint table and AWS section have the load balancer call `/health/ready` at the root, and the spec Assumptions fix the plain `Healthy`/`Unhealthy` body. Probes are infrastructure endpoints, not versioned wallet resources, and probe clients read only the status code. | `/api/v1/health/*` breaks the brief's ALB target. A ProblemDetails 503 would add `code`/`traceId` noise to every probe and diverge from the platform's standard health response. |
