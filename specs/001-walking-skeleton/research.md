# Research: Walking Skeleton

The Technical Context had no NEEDS CLARIFICATION items. The entries below record the choices made
for each dependency and integration point.

## R1. Solution file format

- **Decision**: Classic `Wallet.sln` at the repository root. The .NET 10 SDK's `dotnet new sln`
  writes `.slnx` by default, so it must be created with `--format sln` or written directly.
- **Rationale**: The feature description, the implementer's write scope (`Wallet.sln`) and the
  root-level `dotnet build`/`dotnet test` commands all assume one `*.sln`. Having both a `.sln`
  and a `.slnx` at the root would make `dotnet restore` ambiguous in CI.
- **Alternatives considered**: `.slnx`. It is simpler to edit by hand, but the implementer cannot
  write it and the brief names `Wallet.sln`.
- **Consequence**: The implementer's shell guard blocks commands that name `tests/`, so it cannot
  run `dotnet sln add tests/...`. It adds the two test projects by editing `Wallet.sln` text
  directly (T011): a `Project(...)` entry plus `ProjectConfigurationPlatforms` rows for each.

## R2. Central package management and build properties

- **Decision**: `Directory.Packages.props` (`ManagePackageVersionsCentrally=true`) lists **every**
  package of this feature from the start (T003), test packages included. `Directory.Build.props`
  sets `net10.0`, `Nullable=enable`, `ImplicitUsings=enable` and `TreatWarningsAsErrors=true`.
- **Rationale**: Under CPM, a `PackageReference` without a matching `PackageVersion` fails restore
  (NU1010). The test-writer creates the test `.csproj` files but cannot write the props file, so
  the versions must already exist when the test-writer starts. US3 AS1 requires a clean build with
  warnings as errors.
- **Alternatives considered**: Versions in each csproj. That duplicates versions and lets the
  test-writer pick versions the plan does not list. Adding test versions after the tests are
  written leaves the test projects unrestorable in their red phase, which is not acceptable.

## R3. Test framework and runner mode

- **Decision**: xUnit v3 via `xunit.v3.mtp-off` 4.0.4, `xunit.runner.visualstudio` 4.0.2 and
  `Microsoft.NET.Test.Sdk` 18.12.0 (VSTest mode). Test projects use `OutputType=Exe`, as xUnit v3
  requires.
- **Rationale**: xUnit 4.x enables Microsoft.Testing.Platform v2 by default. On the .NET 10 SDK,
  `dotnet test` in VSTest mode errors for MTP-enabled projects unless `global.json` opts into the
  MTP runner. `ci.yml` uses the VSTest syntax `--logger "trx;LogFilePrefix=results"`, and no agent
  can write `global.json`. The `mtp-off` package keeps the existing commands working.
- **Alternatives considered**: MTP with `global.json` `"test": {"runner": "Microsoft.Testing.Platform"}`.
  It would require changing `ci.yml` (`--report-trx`) and a root file no agent may write. xUnit v2
  is legacy. NUnit and MSTest would work too, but nothing favours them over xUnit v3.

## R4. Readiness check mechanism

- **Decision**: `AddDbContextCheck<WalletDbContext>()` from
  `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore`, on an EF Core `WalletDbContext`
  that has no entity sets yet.
- **Rationale**: The constitution allows PostgreSQL only through EF Core, with raw SQL reserved for
  row-locking reads. The check calls `Database.CanConnectAsync()`. In EFCore.PG that opens a
  connection and runs `SELECT 1`, so a broken pooled connection fails the check instead of
  reporting healthy. The next feature adds entities to the same context, so the context is not
  throwaway code.
- **Alternatives considered**: `AspNetCore.HealthChecks.NpgSql` (Xabaril). It adds a third-party
  dependency and a raw connection outside EF Core. A custom `IHealthCheck` running SQL is raw SQL
  outside a locking read, which the Constraints forbid.

## R5. Health endpoints and response body

- **Decision**: Map `/health/live` with a predicate that excludes every check, and `/health/ready`
  with a predicate that includes every registered check. Use the default `ResultStatusCodes`
  (Unhealthy → 503) and the default writer, which outputs only `Healthy`/`Unhealthy` as text/plain.
  No tags are needed, because liveness never runs checks and readiness runs all of them.
- **Rationale**: FR-001 to FR-003 and the spec Assumptions say probes read only the status code.
  The default writer cannot leak exception text, host names or connection strings.
- **Alternatives considered**: A JSON writer with per-check details (leaks internals, FR-003).
  Tag-based predicates (an extra shared constant with no current benefit).

## R6. Connection-string configuration and startup validation

- **Decision**: The key is `ConnectionStrings:Wallet` (environment variable
  `ConnectionStrings__Wallet`). It is read lazily into `DatabaseOptions` through
  `OptionsBuilder<T>.Configure<IConfiguration>(...)`, validated by `DatabaseOptionsValidator` and
  checked with `ValidateOnStart()`. `appsettings.json` contains no connection string.
- **Rationale**: This is the .NET convention, also used by EF tooling and container platforms.
  Secrets Manager can inject it as an environment variable (brief: AWS). `ValidateOnStart` makes
  host start throw `OptionsValidationException` (FR-004, Principle VI). Lazy binding matters
  because `WebApplicationFactory` configuration overrides are not visible to values read eagerly
  from `builder.Configuration` before `Build()`. Keeping the key out of `appsettings.json` means no
  credential-bearing default is ever committed (FR-008).
- **Alternatives considered**: A `Database:ConnectionString` section, which is non-standard.
  `[Required]` with DataAnnotations, which needs another package and does not reject whitespace.
  An empty placeholder in `appsettings.json`, which adds nothing because the validator already
  names the key.

## R7. `Program` visibility for `WebApplicationFactory<Program>`

- **Decision**: Rely on the ASP.NET Core 10 source generator that emits `public partial class Program`
  for top-level-statement apps. Fallback: an explicit `public partial class Program;` at the end of
  `Program.cs`.
- **Rationale**: This avoids `InternalsVisibleTo` and keeps `Program.cs` minimal.
- **Alternatives considered**: `InternalsVisibleTo` (couples production to a test assembly name).

## R8. PostgreSQL test container

- **Decision**: `Testcontainers.PostgreSql` 4.17.0 with image `postgres:17-alpine`, started once per
  test assembly as an xUnit v3 assembly fixture and disposed at the end. The Ryuk reaper is the
  safety net if the process crashes.
- **Rationale**: Principle III and FR-007 require a real database. One container per assembly keeps
  the suite well under 2 minutes (SC-004). Alpine keeps image pulls fast on CI.
- **Alternatives considered**: One container per test class (slower). Docker Compose service in CI
  (not disposable per run, and Compose is out of scope).
- **Open point**: The major version should match the RDS engine chosen later. See the handoff.

## R9. Simulating an unreachable database deterministically

- **Decision**: Use two mechanisms.
  1. *Unreachable from startup*: connection string with host `db.invalid`. RFC 6761 guarantees the
     name never resolves, and the startup validator accepts it because it is non-empty.
  2. *Outage at runtime*: a dedicated container. The test requests readiness (200), awaits
     `container.StopAsync()`, then requests readiness again (503). This is the same host instance,
     with no sleeps or polling.
- **Rationale**: Both are deterministic and fast. Stopping the container shuts down PostgreSQL's
  connections, so the `SELECT 1` round trip fails immediately.
- **Alternatives considered**: A random closed localhost port (port-reuse race). `docker pause`
  (the TCP handshake completes and the client hangs until timeout). Toxiproxy (extra container and
  package). Toxiproxy would be needed only to test **recovery** (503 → 200), because a restarted
  container gets a new host port. Recovery is guaranteed by design: the check runs on every request
  and nothing is cached. The user decided (2026-12-08) not to add a recovery test; it is an accepted known gap.

## R10. Architecture tests

- **Decision**: Two complementary tests.
  - `Wallet.Domain.Tests/Architecture/DomainDependencyTests`: loads `Wallet.Domain` by assembly
    name and asserts that its referenced assemblies are BCL only (`System.*`, `netstandard`,
    `mscorlib`). This needs no file I/O.
  - `Wallet.Api.IntegrationTests/Architecture/ProjectReferenceTests`: parses the four src
    `.csproj` files with `System.Xml.Linq`. It asserts the exact `ProjectReference` sets, that
    Domain has no `PackageReference`/`FrameworkReference`, and that `Wallet.sln` lists all six
    projects. The repository root is found by walking up from `AppContext.BaseDirectory` to the
    directory that contains `Wallet.sln`.
- **Rationale**: The compiler drops unused assembly references from metadata, so a metadata-only
  check cannot prove declared layer references (Application and Infrastructure have no code yet).
  The csproj check covers declarations, and the metadata check covers actual usage. File reading
  goes in the integration-test project because the domain test project is for pure tests.
- **Alternatives considered**: NetArchTest or ArchUnitNET (type-based rules are vacuous while the
  layers are empty, and they add a package). A third "architecture tests" project (contradicts the
  brief's layout and SC-005).

## R11. Testing the environment-variable override (FR-008)

- **Decision**: One test sets `ConnectionStrings__Wallet` to the shared container's connection
  string, builds the factory with **no** override and expects `/health/ready` → 200. It runs in an
  xUnit collection with `DisableParallelization = true` and restores the previous value on dispose.
- **Rationale**: The test proves the end-to-end override path without racing other tests that
  build hosts.
- **Alternatives considered**: Trusting the `WebApplication.CreateBuilder` defaults without a test,
  which leaves FR-008 unverified.

## R12. Files no agent may write

- **Decision**: The main session adds the root `.gitignore` (T001), with `bin/`, `obj/`,
  `TestResults/`, `.vs/`, `*.user` and `appsettings.*.local.json`. No `global.json` is planned:
  CI pins `10.0.x` and the local SDK is 10.0.115.
- **Rationale**: Without `.gitignore`, the first build leaves `bin/`/`obj/` untracked and they risk
  being committed. The planner, test-writer and implementer scopes do not include root dotfiles.
