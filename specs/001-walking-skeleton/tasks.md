---

description: "Task list for the Walking Skeleton feature"
---

# Tasks: Walking Skeleton

**Input**: Design documents from `/specs/001-walking-skeleton/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/health-endpoints.md, quickstart.md

**Tests**: Required. The constitution (Principle III) and the agent workflow are test-first. Every
behaviour has a `[TEST]` task before its `[IMPL]` task.

**Organization**: Setup, then one group per user story. Each group is a `[TEST]` set followed by its
`[IMPL]` set. The feature closes with the two Principle VII tasks.

## Format: `- [ ] [ID] [P?] [Story?] [TEST|IMPL] (owner) Description`

- **[P]**: Can run in parallel (different files, no dependency on an incomplete task)
- **[US1]/[US2]/[US3]**: User story from spec.md
- **[TEST]**: Written by the **test-writer** (write scope `tests/`)
- **[IMPL]**: Written by the **implementer** (write scope `src/*`, `Wallet.sln`, `Directory.Build.props`,
  `Directory.Packages.props`, `docker-compose.yml`, `specs/*/tasks.md`), except T001, which only
  the **main session** can write
- Tests carry `[Trait("Requirement", "<FR/SC id>")]`. No BR-xx applies to this feature.
- Until T011 adds them to `Wallet.sln`, run the test projects by path:
  `dotnet test tests/<Project>/<Project>.csproj`

---

## Phase 1: Setup (scaffolding, no behaviour)

**Purpose**: Make the test projects restorable and compilable before any test is written (plan.md,
"Workflow deviations" 1). There are deliberately **no** project references and **no** endpoints yet.

- [x] T001 [IMPL] (main session) Add root `.gitignore` for .NET: `bin/`, `obj/`, `TestResults/`, `.vs/`, `*.user`, `appsettings.*.local.json`. File: `.gitignore`. Serves Principle VI ("Secrets MUST NOT be committed") and research R12. No agent scope covers this file.
- [x] T002 [P] [IMPL] (implementer) Create `Directory.Build.props`: `TargetFramework=net10.0`, `Nullable=enable`, `ImplicitUsings=enable`, `TreatWarningsAsErrors=true`. Serves US3 AS1 and Principle IV.
- [x] T003 [P] [IMPL] (implementer) Create `Directory.Packages.props` with `ManagePackageVersionsCentrally=true` and one `PackageVersion` for **every** package in the plan.md NuGet table, at exactly these versions: Npgsql.EntityFrameworkCore.PostgreSQL 10.0.4; Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore 10.0.15; Microsoft.Extensions.Configuration.Abstractions 10.0.15; Microsoft.Extensions.Options 10.0.15; Microsoft.NET.Test.Sdk 18.12.0; xunit.v3.mtp-off 4.0.4; xunit.runner.visualstudio 4.0.2; Microsoft.AspNetCore.Mvc.Testing 10.0.15; Testcontainers.PostgreSql 4.17.0. Do not use 11.x versions, which target .NET 11. Test packages are included now so the test-writer's projects restore (research R2). Serves FR-006 and FR-007.
- [x] T004 [IMPL] (implementer) Create four **bare** src projects, with no `ProjectReference` and no `PackageReference`: `src/Wallet.Domain/Wallet.Domain.csproj`, `src/Wallet.Application/Wallet.Application.csproj`, `src/Wallet.Infrastructure/Wallet.Infrastructure.csproj` (all `Microsoft.NET.Sdk`), and `src/Wallet.Api/Wallet.Api.csproj` (`Microsoft.NET.Sdk.Web`). Also create `src/Wallet.Api/Program.cs` (top-level statements that build and run a `WebApplication`, with no services and no endpoints; see research R7 on `Program` visibility) and `src/Wallet.Api/appsettings.json` (`Logging` and `AllowedHosts` only, **no `ConnectionStrings`**). Depends on T002 and T003. Serves FR-005 and FR-008.
- [x] T005 [IMPL] (implementer) Create `Wallet.sln` in **classic .sln format** (not `.slnx`; `dotnet new sln` defaults to `.slnx` on SDK 10, research R1) containing the four src projects. Verify `dotnet build --nologo` succeeds with 0 warnings. Depends on T004. Serves FR-005 and SC-001.

**Checkpoint**: `dotnet build --nologo` is green from the repository root. There are no tests yet.

---

## Phase 2: User Story 3 - Layer structure and test harness (Priority: P2; runs first because US1/US2 tests need its harness)

**Goal**: The six projects exist, with layer references that point inward, both test projects are in
the solution, and the integration harness runs the real host against a disposable PostgreSQL
container.

**Independent Test**: `dotnet build --nologo` then `dotnet test --nologo --no-build` from the root.
The architecture tests pass, and the integration harness compiles.

### Tests for User Story 3 (test-writer)

- [X] T006 [P] [US3] [TEST] (test-writer) Create `tests/Wallet.Domain.Tests/Wallet.Domain.Tests.csproj` (`OutputType=Exe`. Versionless `PackageReference`s to `Microsoft.NET.Test.Sdk`, `xunit.v3.mtp-off` and `xunit.runner.visualstudio`. `ProjectReference` to `src/Wallet.Domain/Wallet.Domain.csproj` only.) Create `tests/Wallet.Domain.Tests/Architecture/DomainDependencyTests.cs`: load the `Wallet.Domain` assembly by name and assert that every referenced assembly is BCL (`System.*`, `netstandard`, `mscorlib`). This is a guard test, expected **green on first run** (plan.md "Workflow deviations" 2). Record that in the handoff. Serves FR-005, FR-006 and Principle II.
- [X] T007 [P] [US3] [TEST] (test-writer) Create `tests/Wallet.Api.IntegrationTests/Wallet.Api.IntegrationTests.csproj` (`OutputType=Exe`. Versionless `PackageReference`s to `Microsoft.NET.Test.Sdk`, `xunit.v3.mtp-off`, `xunit.runner.visualstudio`, `Microsoft.AspNetCore.Mvc.Testing` and `Testcontainers.PostgreSql`. `ProjectReference` to `src/Wallet.Api/Wallet.Api.csproj`.) Create `tests/Wallet.Api.IntegrationTests/Architecture/RepositoryRoot.cs`, which walks up from `AppContext.BaseDirectory` to the directory containing `Wallet.sln`. Create `tests/Wallet.Api.IntegrationTests/Architecture/ProjectReferenceTests.cs`, which parses the src `.csproj` files with `System.Xml.Linq` and asserts the **exact** `ProjectReference` sets: Domain = {}; Application = {Wallet.Domain}; Infrastructure = {Wallet.Application}; Api = {Wallet.Application, Wallet.Infrastructure}. It also asserts that `Wallet.Domain.csproj` has no `PackageReference` or `FrameworkReference`, and that `Wallet.sln` lists all six projects. Expected **red**: references and test-project entries are missing. Serves FR-005, FR-006, SC-005, US3 AS3 and Principle II.
- [X] T008 [P] [US3] [TEST] (test-writer) Create `tests/Wallet.Api.IntegrationTests/Architecture/CommittedConfigurationTests.cs`: no `src/**/appsettings*.json` file, excluding `bin/` and `obj/`, contains a non-empty value under `ConnectionStrings`. This is a guard test, expected **green on first run**. Depends on T007 (same project). Serves FR-008 and Principle VI.
- [X] T009 [US3] [TEST] (test-writer) Create the integration harness, which has no assertions and is exercised by T012 to T016:
  - `tests/Wallet.Api.IntegrationTests/Support/PostgreSqlContainerFixture.cs`: Testcontainers PostgreSQL with image `postgres:17-alpine` in a named constant, using the image-taking builder constructor. It exposes the connection string and supports `StopAsync`, and it is disposed at the end.
  - `tests/Wallet.Api.IntegrationTests/AssemblyFixtures.cs`: registers the fixture as an xUnit v3 assembly fixture.
  - `tests/Wallet.Api.IntegrationTests/Support/WalletApiFactory.cs`: `WebApplicationFactory<Program>` with three modes: override `ConnectionStrings:Wallet` with a value; override it with null, empty or whitespace; or apply no override.
  - `tests/Wallet.Api.IntegrationTests/Support/UnreachableDatabase.cs`: a connection-string constant with host `db.invalid`.

  Depends on T007. Serves FR-007, US3 AS2 and Principle III.

### Implementation for User Story 3 (implementer)

- [X] T010 [US3] [IMPL] (implementer) Add the layer `ProjectReference`s: `src/Wallet.Application/Wallet.Application.csproj` → Wallet.Domain; `src/Wallet.Infrastructure/Wallet.Infrastructure.csproj` → Wallet.Application; `src/Wallet.Api/Wallet.Api.csproj` → Wallet.Application and Wallet.Infrastructure (composition root, plan Complexity Tracking #1). Add nothing to `Wallet.Domain.csproj`. Depends on T007 being red. Serves FR-005 and Principle II.
- [X] T011 [US3] [IMPL] (implementer) Add `tests/Wallet.Domain.Tests/Wallet.Domain.Tests.csproj` and `tests/Wallet.Api.IntegrationTests/Wallet.Api.IntegrationTests.csproj` to `Wallet.sln` by **editing the file directly** (`Project(...)` entries and `ProjectConfigurationPlatforms` rows). Your shell guard blocks commands that name `tests/` (research R1). Then run `dotnet build --nologo` and `dotnet test --nologo --no-build` from the root: T006, T007 and T008 must be green. Depends on T006, T007, T008, T009 and T010. Serves FR-006 and SC-001. *Done with `dotnet sln add` instead (it writes only `Wallet.sln`); the projects sit in a `tests` solution folder. Accepted by the reviewer.*

**Checkpoint**: US3 AS1 and AS3 are verified by tests. AS2 is verified once T014 runs against the container.

---

## Phase 3: User Story 1 - Operators can tell whether the service is alive (Priority: P1) 🎯 MVP

**Goal**: `GET /health/live` answers 200 `Healthy` regardless of the database.

**Independent Test**: Run `LivenessTests`. Liveness is 200 with a reachable database and with an
unreachable one.

### Tests for User Story 1 (test-writer)

- [X] T012 [US1] [TEST] (test-writer) Create `tests/Wallet.Api.IntegrationTests/Health/LivenessTests.cs`:
  - (a) With the shared container's connection string, `GET /health/live` → 200, `text/plain`, body `Healthy` (US1 AS1, FR-001).
  - (b) With `UnreachableDatabase.ConnectionString`, `GET /health/live` → 200 `Healthy` (US1 AS2, SC-002, and the edge case "database unreachable when the service starts").
  - (c) `GET /health/other` → 404 (edge case). This is a guard, green on first run.

  Requests send no `Idempotency-Key` (edge case). Expected **red** for (a) and (b), which answer 404. Depends on T011.

### Implementation for User Story 1 (implementer)

- [X] T013 [US1] [IMPL] (implementer) Create `src/Wallet.Api/Health/HealthCheckEndpoints.cs`: `public static class HealthCheckEndpoints` with constants `LivenessPath = "/health/live"` and `ReadinessPath = "/health/ready"`, and `MapHealthCheckEndpoints(this IEndpointRouteBuilder)`. For now it maps only `/health/live`, with a predicate that **excludes every check** and the default plain-text writer. In `src/Wallet.Api/Program.cs`, register `AddHealthChecks()` and call `MapHealthCheckEndpoints()`. Routes stay at the root, outside `/api/v1` (plan Complexity Tracking #2). Makes T012 green. Depends on T012. Serves FR-001, FR-003 and Principle VI (no magic strings).

**Checkpoint**: US1 is fully functional and its tests pass.

---

## Phase 4: User Story 2 - The load balancer only sends traffic to instances that can serve it (Priority: P1)

**Goal**: `GET /health/ready` is 200 when PostgreSQL is reachable and 503 `Unhealthy` (no internals)
when it is not. A missing or empty connection string stops startup, and the connection string can
be overridden by an environment variable.

**Independent Test**: Run `ReadinessTests`, `DatabaseConfigurationTests` and
`EnvironmentVariableConfigurationTests`.

### Tests for User Story 2 (test-writer)

- [ ] T014 [P] [US2] [TEST] (test-writer) Create `tests/Wallet.Api.IntegrationTests/Health/ReadinessTests.cs`:
  - (a) With the shared container, `GET /health/ready` → 200, `text/plain`, `Healthy` (US2 AS1, FR-002, FR-007).
  - (b) With `UnreachableDatabase.ConnectionString` → 503, body exactly `Unhealthy`. The body must not contain `db.invalid`, `Host=`, `Npgsql` or `Exception` (US2 AS2, FR-003, edge case "unreachable at startup").
  - (c) Using a **dedicated** `PostgreSqlContainerFixture` instance and one factory/client: `/health/ready` → 200, then `await` the container's `StopAsync()`, then `/health/ready` → 503 (SC-003, US2 Independent Test).

  No `Thread.Sleep`, `Task.Delay` or polling. Expected **red**: 404. Depends on T013.
- [ ] T015 [P] [US2] [TEST] (test-writer) Create `tests/Wallet.Api.IntegrationTests/Configuration/DatabaseConfigurationTests.cs`: a theory over `ConnectionStrings:Wallet` = null (missing), `""` and `"   "`. Starting the host (e.g. creating the client) throws `OptionsValidationException`, and its message contains `ConnectionStrings:Wallet` (FR-004, Principle VI, edge case "missing or empty"). Expected **red**: the host starts. Depends on T013.
- [ ] T016 [US2] [TEST] (test-writer) Create `tests/Wallet.Api.IntegrationTests/Configuration/EnvironmentVariableCollection.cs`, a collection definition with `DisableParallelization = true`. Create `tests/Wallet.Api.IntegrationTests/Configuration/EnvironmentVariableConfigurationTests.cs` in that collection: set the process environment variable `ConnectionStrings__Wallet` to the shared container's connection string, create `WalletApiFactory` in **no-override** mode, and expect `GET /health/ready` → 200. Restore the previous value on dispose (FR-008, research R11). Expected **red**: 404. Depends on T013.

### Implementation for User Story 2 (implementer)

- [ ] T017 [US2] [IMPL] (implementer) Add versionless `PackageReference`s for Npgsql.EntityFrameworkCore.PostgreSQL, Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore, Microsoft.Extensions.Configuration.Abstractions and Microsoft.Extensions.Options to `src/Wallet.Infrastructure/Wallet.Infrastructure.csproj`. Create `src/Wallet.Infrastructure/Persistence/DatabaseOptions.cs` (`public sealed class`, `const string ConnectionStringName = "Wallet"`, `string? ConnectionString`). Create `src/Wallet.Infrastructure/Persistence/DatabaseOptionsValidator.cs` (`IValidateOptions<DatabaseOptions>`). Rule, quoted from data-model.md: the value "MUST be non-null, non-empty and not whitespace-only". On violation, validation fails, and the failure message names `ConnectionStrings:Wallet` and **never** includes the value. Depends on T014, T015 and T016 being red. Serves FR-004, FR-008, FR-003 and Principle VI.
- [ ] T018 [US2] [IMPL] (implementer) Create `src/Wallet.Infrastructure/Persistence/WalletDbContext.cs` (`public sealed class WalletDbContext : DbContext`, options constructor, **no DbSet, no migration**). Create `src/Wallet.Infrastructure/InfrastructureServiceCollectionExtensions.cs` with `AddInfrastructure(this IServiceCollection)`:
  - Options populated **lazily** from `IConfiguration.GetConnectionString(DatabaseOptions.ConnectionStringName)`, never read eagerly in `Program.cs` (research R6).
  - Register the validator, and call `ValidateOnStart()`.
  - `AddDbContext<WalletDbContext>` with `UseNpgsql` and the validated options value.
  - `AddHealthChecks().AddDbContextCheck<WalletDbContext>(...)`, with the check name `database` held in a named constant (Principle VI).

  Depends on T017. Serves FR-002, FR-004, the Constraints (EF Core, no raw SQL) and Principle II.
- [ ] T019 [US2] [IMPL] (implementer) In `src/Wallet.Api/Program.cs`, call `AddInfrastructure()`. In `src/Wallet.Api/Health/HealthCheckEndpoints.cs`, map `ReadinessPath` with a predicate that **includes every registered check**, the default `ResultStatusCodes` (Unhealthy → 503) and the default plain-text writer. **No** detailed or JSON writer (FR-003, contracts/health-endpoints.md). Makes T014, T015 and T016 green, and T012 stays green. Depends on T013 and T018. Serves FR-002, FR-003 and SC-003.

**Checkpoint**: All user stories pass. `dotnet test --nologo --no-build` from the root is fully green.

---

## Phase 5: Polish and Principle VII closing tasks

- [ ] T020 [IMPL] (implementer) Run the validation in `specs/001-walking-skeleton/quickstart.md` sections 1 and 2:
  - `dotnet build --nologo` with 0 warnings (SC-001, US3 AS1).
  - `time dotnet test --nologo --no-build` under 2 minutes with 0 failures (SC-001, SC-004).
  - `docker ps -a --filter "label=org.testcontainers=true"` shows no leftover PostgreSQL container (US3 AS2).

  Report the timings. This task changes no files. Depends on T019.

**Closing task 1 of 2: remove unused code (one commit; Principle VII; no behaviour change; build and tests green before and after)**

- [ ] T021 [P] [IMPL] (implementer) Remove unused or unreachable code under `src/` and in `Directory.Packages.props`: unused `using` directives, unreferenced members, and any `PackageVersion` that no project references. Files: `src/**/*.cs`, `src/**/*.csproj`, `Directory.Packages.props`. Depends on T020.
- [ ] T022 [P] [TEST] (test-writer) Remove unused or unreachable code under `tests/`: unused `using` directives, unused helpers, and unused `WalletApiFactory` modes. Files: `tests/**/*.cs`, `tests/**/*.csproj`. Depends on T020.

**Closing task 2 of 2: refactor duplication (separate commit; Principle VII; no behaviour change; build and tests green before and after)**

- [ ] T023 [P] [IMPL] (implementer) Refactor duplicated code under `src/`, for example the repeated health-check mapping options in `src/Wallet.Api/Health/HealthCheckEndpoints.cs`. Files: `src/**/*.cs`. Depends on T021 and T022.
- [ ] T024 [P] [TEST] (test-writer) Refactor duplicated code under `tests/`, for example repeated factory/client creation and repeated status/body assertions in `tests/Wallet.Api.IntegrationTests/Health/*.cs` and `tests/Wallet.Api.IntegrationTests/Configuration/*.cs`. Files: `tests/**/*.cs`. Depends on T021 and T022.

---

## Dependencies & Execution Order

### Ordered task list

| # | ID | Kind | Owner | Depends on |
|---|---|---|---|---|
| 1 | T001 | IMPL | main session | none |
| 2 | T002 | IMPL | implementer | none |
| 3 | T003 | IMPL | implementer | none |
| 4 | T004 | IMPL | implementer | T002, T003 |
| 5 | T005 | IMPL | implementer | T004 |
| 6 | T006 | TEST | test-writer | T005 |
| 7 | T007 | TEST | test-writer | T005 |
| 8 | T008 | TEST | test-writer | T007 |
| 9 | T009 | TEST | test-writer | T007 |
| 10 | T010 | IMPL | implementer | T007 (red) |
| 11 | T011 | IMPL | implementer | T006, T007, T008, T009, T010 |
| 12 | T012 | TEST | test-writer | T011 |
| 13 | T013 | IMPL | implementer | T012 (red) |
| 14 | T014 | TEST | test-writer | T013 |
| 15 | T015 | TEST | test-writer | T013 |
| 16 | T016 | TEST | test-writer | T013 |
| 17 | T017 | IMPL | implementer | T014, T015, T016 (red) |
| 18 | T018 | IMPL | implementer | T017 |
| 19 | T019 | IMPL | implementer | T013, T018 |
| 20 | T020 | IMPL | implementer | T019 |
| 21 | T021 | IMPL | implementer | T020 |
| 22 | T022 | TEST | test-writer | T020 |
| 23 | T023 | IMPL | implementer | T021, T022 |
| 24 | T024 | TEST | test-writer | T021, T022 |

### Agent groups (CLAUDE.md workflow)

| Group | test-writer | implementer | Reviewer, then commit |
|---|---|---|---|
| 0 Setup | none | T002–T005 (T001 by the main session) | commit "scaffold solution" |
| 1 US3 | T006–T009 | T010–T011 | commit |
| 2 US1 | T012 | T013 | commit |
| 3 US2 | T014–T016 | T017–T019 | commit |
| 4 Validation | none | T020 | no commit (no file changes) |
| 5 Cleanup | T022 | T021 | **one** commit "remove unused code" |
| 6 Refactor | T024 | T023 | **one** commit "refactor duplication" |

### Story dependencies

- **US3 (Phase 2)** runs first despite P2, because the US1/US2 tests need its harness and the solution entries.
- **US1 (Phase 3)** depends on US3.
- **US2 (Phase 4)** depends on US1 only because both edit `HealthCheckEndpoints.cs` and `Program.cs`. Its tests are independent of US1's.

### Parallel opportunities

- T002 and T003. T006 with T007. T008 with T009 (both after T007). T014 with T015 (T016 is separate because of its non-parallel collection, but can also be written alongside). T021 with T022. T023 with T024.

## Parallel Example: User Story 2

```text
Task: "T014 ReadinessTests in tests/Wallet.Api.IntegrationTests/Health/ReadinessTests.cs"
Task: "T015 DatabaseConfigurationTests in tests/Wallet.Api.IntegrationTests/Configuration/DatabaseConfigurationTests.cs"
```

## Implementation Strategy

1. Setup (T001–T005), then the build is green.
2. US3 (T006–T011): structure and harness, so `dotnet test` from the root runs both projects.
3. **MVP**: US1 (T012–T013): liveness answers.
4. US2 (T014–T019): readiness, startup validation and env-var override.
5. Validate (T020), then the two Principle VII commits (T021–T022, T023–T024).

## Notes

- Never use `UseInMemoryDatabase`, SQLite, a mocked `DbContext`, `Thread.Sleep` or `Task.Delay` (the `scan-cs` hook enforces this).
- No migrations exist or are created in this feature.
- Known coverage gap (accepted by the user on 2026-12-08): the edge case "readiness answers 503 *until the database is reachable*" is covered for outage (200 → 503, T014c) but not for **recovery** (503 → 200). Recovery holds by design, because the check runs on every request with no caching (research R9). An automated recovery test needs Toxiproxy (an extra container and package), since a restarted Testcontainers container gets a new host port. Not added in this feature.
- Review follow-up for T022: `CommittedConfigurationTests` must find the `ConnectionStrings` section case-insensitively, as .NET configuration does.
- Guard tests that are green on first run: T006, T008 and T012(c). All other tests must start red.
- No NuGet package outside the plan.md table may be added without the user's approval.
