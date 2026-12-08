# Research: Create Account

The Technical Context has no NEEDS CLARIFICATION item. Each entry records a choice, why it was
made and what was rejected. The four open questions of the first planning pass were answered by
the user on 2026-12-08 (spec Clarifications, FR-018–FR-021): D1 and D4 as recommended, D2 changed
to 415, and D3 changed to OpenAPI and Scalar in this feature.

## R1. Unused `using` directives fail the build (IDE0005)

- **Decision**: Three settings together:
  1. `Directory.Build.props`: `EnforceCodeStyleInBuild=true` (code-style analyzers run in
     `dotnet build`) and `GenerateDocumentationFile=true` (IDE0005 only reports on build when XML
     documentation is generated; see the IDE0005 docs and dotnet/roslyn#41640).
  2. `Directory.Build.props`: `NoWarn` gains `CS1591`. Generating the documentation file makes
     every public member without an XML comment a CS1591 warning, which `TreatWarningsAsErrors`
     turns into an error. XML comments on every public member are not a project rule.
  3. Root `.editorconfig`: `[*.cs]` sets `dotnet_diagnostic.IDE0005.severity = warning`
     (an error through `TreatWarningsAsErrors`). The rule is `hidden` by default, so without this
     line the two properties above report nothing.
- **Generated migrations**: EF Core writes `using System;` and other directives that are redundant
  under `ImplicitUsings`. Migrations are generated code and immutable once committed (Constraints),
  so they must never need an edit to pass the build. `.editorconfig` marks
  `src/Wallet.Infrastructure/Persistence/Migrations/*.cs` with `generated_code = true`; analyzers,
  IDE0005 included, do not report on generated code.
- **Who writes it**: `.editorconfig` is a root dotfile outside every agent's write scope
  (`.claude/sdd-workflow/config.json`), so the main session writes it, as it wrote `.gitignore` in
  001 (T001 there). `Directory.Build.props` is the implementer's.
- **Order**: Group 0 (the first group), so every file written later is held to the rule. A guard
  test (`CodeStyleConfigurationTests`) pins the three settings so a later edit cannot silently drop
  them. The implementer also proves the rule fires once, by adding an unused `using` to a src file,
  seeing the build fail with IDE0005, and reverting.
- **Alternatives considered**: `AnalysisModeStyle=All` (turns on every IDE rule as a warning, far
  beyond the goal). A `.globalconfig` under `src/` included through `GlobalAnalyzerConfigFiles`
  (keeps the change in the implementer's scope, but hides a repository-wide setting in `src/` and
  editors do not pick it up the way they read `.editorconfig`). Relying on the Principle VII
  cleanup task alone (what 001 did; it misses directives that later edits leave behind).

## R2. Test data isolation on one shared database

- **Decision**: **Unique data per test plus targeted assertions.** One PostgreSQL container per test
  assembly (unchanged from 001). Tests never delete data. Every test that writes uses values no
  other test uses, and every assertion about stored data is scoped to those values:
  - `TestCpf.Next()` (test-side) returns a fresh valid CPF on every call: a process-wide counter
    gives the 9-digit base, the test code computes both check digits itself (an independent oracle,
    not the production `Cpf`), and it skips repeated-digit values and the brief's example
    `52998224725`. The container is new on every run, so uniqueness within one process is enough.
  - `TestCpf.NextWithWrongCheckDigit()` returns a fresh 11-digit string that fails only the check
    digits, so even invalid-CPF requests carry a value nobody else sends.
  - `TestOwnerName.Next()` returns a fresh name (fixed prefix plus the counter), at most 200
    characters.
  - The literal `52998224725` appears in exactly one integration test (US1 AS1). Every other
    integration test uses `TestCpf`.
- **How the counting assertions stay correct** (the 001 lesson): no assertion counts the whole
  `accounts` table.
  - "No account was created" (400 cases): every rejected request carries at least one fresh marker
    (a fresh valid CPF when the name is the invalid field, a fresh name when the CPF is invalid, a
    fresh wrong-check-digit CPF plus a fresh over-long name when both are invalid, and a fresh name
    or CPF embedded in malformed or non-object bodies; a `null` or empty body carries no data an
    account could be built from, so only its response is asserted). The test asserts zero rows whose
    `owner_document` equals the CPF marker or whose `owner_name` equals the test's `TestOwnerName.Next()` name
    (`CountByOwnerNameAsync`, exact match); prefix counting (`CountByOwnerNamePrefixAsync`) is only for the
    `NextTooLong()` marker, the text up to and including its `-` terminator.
  - "Exactly one account exists" (409 and concurrency): count rows `WHERE owner_document = <fresh CPF>`.
    It must be 1.
  - Global invariants that hold for every row at all times stay global: "no two accounts share a
    CPF" (`GROUP BY owner_document HAVING count(*) > 1` is empty) and `balance >= 0`. "Balance is
    0.0000" (SC-005) is asserted only for the accounts the test created, because deposits (a later
    feature) will make it false globally.
- **Rationale**: Tests keep running in parallel across classes, as xUnit does by default. Nothing
  depends on execution order. No new package. The scheme scales to later features: deposit and
  transfer tests create their own fresh accounts and assert on them.
- **Alternatives considered**:
  - *Respawn reset between tests*: a reset deletes rows that tests in other collections are using
    at that moment, so every database test would have to join one serial collection. The suite gets
    slower with each feature, and Respawn is a new package.
  - *Template database per test class* (`CREATE DATABASE … TEMPLATE`): full isolation with exact
    global counts, but it needs per-class fixture plumbing, admin SQL in tests and a factory per
    database. Targeted assertions already give the same guarantees for less code.
  - *One container per test or class*: seconds per container; breaks the 2-minute suite budget.

## R3. Getting the schema into the test database

- **Decision**: `PostgreSqlContainerFixture.InitializeAsync` starts the container and then applies
  the EF Core migrations with `Database.MigrateAsync()` on a `WalletDbContext` built from the
  container's connection string (`UseNpgsql`). Every fixture instance migrates, including the
  dedicated container of the readiness outage test (harmless; well under a second).
- **Rationale**: The tests then run against exactly the schema that production gets from the same
  migrations, not a schema derived from the current model. EF Core 9+ makes `Migrate` throw when the
  model has changes without a migration, so a forgotten migration fails the whole suite at start.
  `AccountSchemaTests` also asserts `HasPendingModelChanges()` is false.
- **Alternatives considered**: `EnsureCreated` (bypasses migrations, so a broken migration would go
  unnoticed). Migrating at application start-up (the brief allows it only in Development; it is a
  Delivery-feature concern; and every `WalletApiFactory` instance would run it).

## R4. Creating the first migration within the project's guards

- **Decision**:
  - The `dotnet-ef` CLI comes from a **local tool manifest**, `.config/dotnet-tools.json`, pinned
    to `10.0.15` (the EF Core version that Npgsql 10.0.4 resolves to locally). It is a root
    dot-directory, so the main session creates it (`dotnet new tool-manifest`, then
    `dotnet tool install dotnet-ef --version 10.0.15`). No global tool is installed on this machine.
  - `Microsoft.EntityFrameworkCore.Design` 10.0.15 is referenced by `Wallet.Api` (the startup
    project) with `PrivateAssets=all`, so it never flows into the published app's dependencies.
  - `WalletDesignTimeDbContextFactory` (`IDesignTimeDbContextFactory<WalletDbContext>`) in
    `Wallet.Infrastructure` creates the context with `UseNpgsql()` and no connection string.
    Without it, the tools would build the app host, and `DatabaseOptions` validation would stop it
    because no connection string is configured at design time. `migrations add` needs no
    connection; `database update` takes `--connection`.
  - Command, run from the repository root by the implementer (T016):
    `dotnet tool restore` then
    `dotnet ef migrations add CreateAccounts --project src/Wallet.Infrastructure --startup-project src/Wallet.Api --output-dir Persistence/Migrations`.
- **Guards**:
  - `.claude/settings.json` puts `dotnet ef migrations add` behind an **ask** prompt: the user
    approves the one invocation. If the prompt cannot be answered (an unattended run), the
    implementer stops and reports, and the main session runs the same command.
  - `.claude/hooks/guard-migrations.sh` blocks Write/Edit on any committed `*/Migrations/*.cs`
    (the model snapshot is exempt). The migration is **generated, never hand-written or
    hand-edited**. If the generated schema is wrong before the first commit, the implementer fixes
    the model configuration, deletes the three uncommitted generated files (migration, designer,
    snapshot) and generates again. `dotnet ef migrations remove` is on the deny list, so it is not
    used. After the commit, any schema change is a new migration (Constraints).
  - `scan-cs.sh` skips `Migrations/`; `.editorconfig` marks the folder as generated code (R1).
- **Alternatives considered**: A global `dotnet-ef` install (not reproducible). Design package in
  Infrastructure with Infrastructure as the startup project (class libraries lack a
  `runtimeconfig.json`, which the EF tools need). Hand-writing the migration (error-prone, and the
  snapshot would drift from the model).

## R5. Schema: the brief's table plus the constraints the database can express

- **Decision**: Table `accounts` exactly as in the brief, with explicit snake_case names:

  | Object | Definition |
  |---|---|
  | `pk_accounts` | `PRIMARY KEY (id)`, `id uuid`, never generated by the database |
  | `owner_name` | `varchar(200) NOT NULL` |
  | `owner_document` | `char(11) NOT NULL` |
  | `balance` | `numeric(19,4) NOT NULL DEFAULT 0` |
  | `created_at`, `updated_at` | `timestamptz NOT NULL` |
  | `ux_accounts_owner_document` | `UNIQUE INDEX ON accounts (owner_document)` (BR-06) |
  | `ck_accounts_balance_non_negative` | `CHECK (balance >= 0)` (BR-03, brief SQL) |
  | `ck_accounts_owner_document_digits` | `CHECK (owner_document ~ '^[0-9]{11}$')` (BR-06 "stored digits only") |
  | `ck_accounts_owner_name_not_blank` | `CHECK (btrim(owner_name) <> '')` (BR-06 "1–200 characters") |

- **Rationale**: Principle I says rules the database can express are also database constraints,
  and the brief says check constraints back up BR-06. The digits-only and non-blank checks are
  simple, stable expressions. The CPF **check-digit** algorithm stays in the domain only: written
  in SQL it would be a second copy of a business rule in SQL, which Principle II forbids, and the
  unique index plus format check already protect integrity.
- **Naming**: explicit `ToTable`/`HasColumnName`/`HasDatabaseName` in an
  `IEntityTypeConfiguration<Account>`, not the `EFCore.NamingConventions` package (third-party,
  one table so far). The unique index name is a public constant on the configuration class,
  because the repository needs it to recognise the violation (R6).

## R6. One account per CPF under concurrency (FR-007, FR-008)

- **Decision**: The unique index is the only arbiter. `AccountRepository.AddAsync` inserts and
  saves. On `DbUpdateException` whose inner exception is a `PostgresException` with
  `SqlState == PostgresErrorCodes.UniqueViolation` **and** `ConstraintName == ux_accounts_owner_document`,
  it throws the domain's `AccountAlreadyExistsException`. Any other database error propagates and
  becomes 500. There is **no** "does this CPF exist?" pre-check.
- **Rationale**: A pre-check cannot prevent the race (two requests both see "absent" and both
  insert), so the index must decide anyway. With no pre-check, the sequential duplicate (US2 AS1)
  and the concurrent loser (US2 AS2) take the same code path, and the concurrency test exercises
  it on every run. Read Committed (the default) is enough: an insert that conflicts with an
  uncommitted insert of the same key waits for it, then fails with 23505 when it commits. No row
  locks, so there is nothing to deadlock. Matching the constraint name keeps a primary-key
  collision (impossible in practice with UUID v7) from being reported as "account already exists".
- **Alternatives considered**: Pre-check plus index (two round trips, and the 409 still needs the
  exception path). `INSERT … ON CONFLICT DO NOTHING` (raw SQL for a write, against the Constraints).
  `SERIALIZABLE` transactions (serialization failures need retries).

## R7. Where CPF and owner-name rules live (BR-06)

- **Decision**: Domain value objects in `Wallet.Domain/Accounts`: `Cpf` and `OwnerName`, each with
  `TryCreate` (returns a failure message) and `Parse` (throws `DomainValidationException`, used to
  rebuild values read from the database). `Account.Open(...)` calls both, collects every failure
  and throws one `DomainValidationException` listing them all (US1 AS5).
- **CPF rules** (FR-005, Clarifications): exactly 11 characters, each an ASCII digit `'0'`–`'9'`
  (`char.IsDigit` would accept Arabic-Indic and full-width digits, so it is not used); not one digit
  repeated 11 times; both check digits correct (mod-11, weights 10→2 then 11→2, remainder < 2 → 0).
  No trimming and no stripping of punctuation: `" 52998224725"` and `"529.982.247-25"` are invalid.
  Stored exactly as received.
- **Owner-name rules** (FR-004, edge cases): trim leading and trailing white space
  (`string.Trim()`), then require 1 to 200 **Unicode code points** (`EnumerateRunes().Count()`).
  PostgreSQL's `varchar(200)` counts code points too, so a value the domain accepts always fits the
  column. Counting UTF-16 units would reject valid 200-character names that contain emoji; counting
  grapheme clusters could accept names that overflow the column and fail with a 500. The trimmed
  value is stored; inner spacing and case are untouched.
- **Control characters (confirmed by the user, FR-018, Edge-Case-NameControlCharacters)**: reject
  names that contain any Unicode control character (category `Cc`, e.g. U+0000, tab, newline) with
  `VALIDATION_ERROR` on `ownerName`. PostgreSQL text cannot store U+0000, so without this rule such a
  name would produce a 500 instead of a 400.
- **Reading stored rows (decided by the main session after the Group 2 review)**: the EF value
  converters keep rebuilding values with `Parse`, so a stored row that breaks a domain rule is never
  loaded silently. But such a row is a server-side data fault, not a client error: the converters
  catch `DomainValidationException` and throw `InvalidOperationException` ("A stored account row
  violates a domain rule."), which the error handler maps to 500 INTERNAL_ERROR. The message never
  contains the stored value (FR-016). The database only checks digits-only and not-blank; the check
  digits stay in the domain. Rejected: a non-validating rehydration factory (would load bad data
  and let it flow into money operations); letting `DomainValidationException` escape (a corrupt row
  would surface as a 400 blaming the client).

## R8. Validation errors: aggregation and field names

- **Decision**: `DomainValidationException` carries `IReadOnlyList<ValidationFailure>`;
  `ValidationFailure(string Field, string Message)`. `Field` is the domain property name
  (`nameof(Account.OwnerName)`, `nameof(Account.OwnerDocument)`). The Api converts it with
  `JsonNamingPolicy.CamelCase`, giving `ownerName` and `ownerDocument`, the request's JSON names.
- **Rationale**: Rules and messages stay in the domain; the domain knows nothing of JSON.
- **Messages** (English, never echo the value): see data-model.md.

## R9. Error-handling infrastructure (FR-006, FR-011–FR-013; reused by later features)

- **Decision**:
  - `AddProblemDetails` with `CustomizeProblemDetails` that always sets the `traceId` extension
    (`Activity.Current?.Id ?? HttpContext.TraceIdentifier`). Every problem response is
    `application/problem+json`.
  - One `IExceptionHandler`, `ProblemDetailsExceptionHandler`, maps exceptions to problems through
    `WalletProblemDetails`, a factory with one method per error code:
    `DomainValidationException` → 400 `VALIDATION_ERROR` with `errors`;
    `BadHttpRequestException` with `StatusCode == 415` → 415 `UNSUPPORTED_MEDIA_TYPE` (see below);
    any other `BadHttpRequestException` → 400 `VALIDATION_ERROR` (see below);
    `AccountNotFoundException` → 404 `ACCOUNT_NOT_FOUND`;
    `AccountAlreadyExistsException` → 409 `ACCOUNT_ALREADY_EXISTS`;
    anything else → 500 `INTERNAL_ERROR`, logged at Error, with no detail in the body.
  - `RouteHandlerOptions.ThrowOnBadRequest = true` in every environment. By default minimal APIs
    only throw `BadHttpRequestException` in Development and otherwise answer an empty 400. With the
    flag, malformed bodies reach the handler everywhere and get the documented shape.
    `WebApplicationFactory` runs the host as `Development`, where the flag is on anyway, so one
    validation test and one 415 test run the host as `Production` to prove the explicit setting.
  - Body-binding failures: if the inner `JsonException.Path` names a property (`$.ownerDocument`),
    the `errors` key is that property in camelCase with "The value has an invalid JSON type.";
    otherwise (invalid JSON, a non-object body, an empty body) the key is `body`.
  - `UseExceptionHandler()` is the first middleware. .NET 10 no longer writes the middleware's own
    error log for exceptions an `IExceptionHandler` handles, so 400/404/409 do not produce error
    logs; the handler logs only the 500 case.
- **What the framework throws** (verified in `RequestDelegateFactory.cs`, release/10.0), with
  `ThrowOnBadRequest = true`:

  | Request | Exception | `StatusCode` | Inner exception |
  |---|---|---|---|
  | body present, `Content-Type` absent | `BadHttpRequestException` (`UnexpectedJsonContentType`) | 415 | none |
  | body present, `Content-Type` not JSON (e.g. `text/plain`) | none: routing's `AcceptsMatcherPolicy` selects a built-in 415 endpoint (the endpoint accepts only `application/json`) before the handler or `RequestDelegateFactory` runs | 415 | none |
  | invalid JSON, wrong JSON type for a property, non-object body | `BadHttpRequestException` (`InvalidJsonRequestBody`) | 400 | the `JsonException` |
  | body `null`, or empty with a JSON `Content-Type` | `BadHttpRequestException` (`ImplicitBodyNotProvided`) | 400 | none |

  The content-type check runs only when the request can carry a body (`CanHaveBody`). A POST with
  an **empty** body and no `Content-Type` therefore skips it and ends as "no body provided": 400
  `VALIDATION_ERROR` with key `body`, not 415.
- **Non-JSON `Content-Type` (decided by the user, FR-019, Edge-Case-NonJsonContentType)**: the
  handler keys on `BadHttpRequestException.StatusCode == 415` (not on message text) and writes
  **415 `UNSUPPORTED_MEDIA_TYPE`**, a ProblemDetails with `code` and `traceId`, no `errors`. The
  brief's Errors table has the new row. The status is kept as the framework set it; it is never
  turned into 400.
- **Out of scope**: framework responses with no exception (an unmatched route's 404, a 405) keep
  their empty bodies. The spec defines no code for them.
- **Alternatives considered**: Result objects instead of domain exceptions (the brief's layout
  names "domain exceptions"). Endpoint filters per endpoint (every later endpoint would repeat them).

- **Correction found while implementing (Group 3)**: for a non-JSON `Content-Type` such as `text/plain`, .NET 10
  does not throw: routing's `AcceptsMatcherPolicy` picks a built-in 415 endpoint with an empty body before
  `RequestDelegateFactory` runs (a missing `Content-Type` passes that policy and reaches the factory, which
  throws), so the exception handler never runs. The Api
  therefore also registers `UseStatusCodePages` with `UnsupportedMediaTypeStatusCodeWriter`, which writes the
  same 415 `UNSUPPORTED_MEDIA_TYPE` problem **only** for status 415; every other empty response keeps its empty
  body (contracts: "Not covered"). The exception-handler path still covers the missing-`Content-Type` case.

- **Other `BadHttpRequestException` statuses (decided by the main session after the Group 3 review)**: the
  handler maps only `StatusCode == 400` (→ 400 `VALIDATION_ERROR`, key `body`) and `415` (→ 415
  `UNSUPPORTED_MEDIA_TYPE`). Any other status Kestrel raises (413 body too large, 408 slow body, 431 headers
  too large) is left unhandled so the response keeps its real status with an empty body, like an unmatched
  route (contracts: "Not covered"). Rejected: turning them into 400 (blames the JSON shape, wrong status)
  or 500 (it is a client error). No test: TestServer does not enforce Kestrel's limits.

## R10. JSON shape of money and timestamps

- **Decision**:
  - **Money**: a global `JsonConverter<decimal>` (`MoneyJsonConverter`) writes every decimal as a
    JSON number with exactly four fraction digits (`0.0000`, `150.2500`). Every decimal in this API
    is money (balance now; amount and balanceAfter later). The converter does not round: a value
    with more than four decimal places is a defect upstream (rounding is the domain's job, BR-01),
    and it throws `InvalidOperationException`, which surfaces as a 500. Reading uses
    `Utf8JsonReader.GetDecimal()` unchanged.
  - **Timestamps**: a global `JsonConverter<DateTimeOffset>` (`UtcTimestampJsonConverter`) writes
    UTC ISO-8601 with millisecond precision and a `Z` suffix: `2026-12-07T15:00:00.000Z`. Without
    it, System.Text.Json writes `+00:00`. Fixed precision makes create and read responses
    byte-identical (SC-001). Confirmed by the user (FR-021).
  - **Numbers are numbers only**: the API's JSON options set `NumberHandling = Strict`. The web
    defaults (`AllowReadingFromString`) would accept `"150.25"` for amounts in later features and
    would make the OpenAPI schema of every decimal `["number","string"]` with a pattern (R17).
- **Rationale**: System.Text.Json writes a decimal with its own scale, so an in-memory `0m` prints
  `0` while a value read from `numeric(19,4)` prints `0.0000`. The converter makes the output
  independent of where the value came from (FR-014).

## R11. Identifiers and time

- **Decision**:
  - `CreateAccountHandler` reads `TimeProvider.GetUtcNow()` once. `Account.Open` truncates it to
    whole milliseconds, uses it for `CreatedAt` and `UpdatedAt`, and creates the id with
    `Guid.CreateVersion7(createdAt)` (BCL, allowed in Domain).
  - Why milliseconds: a UUID v7 embeds a millisecond timestamp, so the id and `createdAt` agree
    exactly. PostgreSQL stores microseconds and .NET ticks are 100 ns, so without truncation the
    create response (in memory) and the read response (from the database) could differ (SC-001).
  - `TimeProvider.System` is registered with `TryAddSingleton` in `AddApplication()`. Integration
    tests replace it with `FakeTimeProvider` through `ConfigureTestServices`.
- **Ordering** (US1 AS2): two accounts created in different milliseconds sort by id in creation
  order, compared as canonical lowercase strings (ordinal), which is also PostgreSQL's `uuid`
  order. The test makes this deterministic with `FakeTimeProvider.Advance(1 ms)` between the two
  creates. **Known limit**: two accounts created in the same millisecond get ids in random
  relative order (.NET's `CreateVersion7` has no intra-millisecond counter). FR-002's "sorts by
  creation time" holds at millisecond resolution.

## R12. Reading an account whose id is not a GUID

- **Decision**: The route parameter is a string (`/api/v1/accounts/{id}`, no `:guid` constraint).
  The endpoint parses it with `Guid.TryParse`; on failure it returns the same `ACCOUNT_NOT_FOUND`
  problem as a well-formed id with no account (spec Assumptions, FR-011).
- **Alternatives considered**: `{id:guid}` (a non-GUID would hit the unmatched-route 404 with an
  empty body and no `code`).

- **Non-canonical GUID forms (decided by the main session after the Group 5 review)**: the endpoint uses
  `Guid.TryParse`, so the same account is also reachable as uppercase, `N` (32 hex), braced or parenthesised
  forms. That is accepted: they denote the same identifier, responses always return the canonical lowercase
  `D` form, and `Location` uses it. Rejecting them (`TryParseExact("D")`) adds a rule with no client benefit.

## R13. No CPF in logs (FR-016)

- **Decision**: `CreateAccountHandler` logs `Account {AccountId} created` at Information, with no
  CPF and no name. EF Core sensitive-data logging stays off (parameter values are logged as `?`).
  The connection string never sets `Include Error Detail`, so Npgsql redacts the `DETAIL` line of a
  unique violation (which would contain the CPF). `AccountLoggingTests` capture every log entry
  through a test logger provider and assert the CPF never appears in a message, its state values or
  an exception's text, for a 201, a 409 and a 400.
- **Known noise**: EF Core logs `SaveChanges` failures at Error, so each 409 writes one error log
  without the CPF. Lowering that event's level would hide real failures too, so it stays.

## R14. Packages

| Package | Version | Project | Why |
|---|---|---|---|
| `Microsoft.EntityFrameworkCore.Design` | 10.0.15 | Wallet.Api (`PrivateAssets=all`) | Required by the `dotnet ef` tools in the startup project (R4). |
| `Microsoft.Extensions.DependencyInjection.Abstractions` | 10.0.15 | Wallet.Application | `AddApplication()` registration extension. |
| `Microsoft.Extensions.Logging.Abstractions` | 10.0.15 | Wallet.Application | `ILogger<T>` in `CreateAccountHandler` (FR-016). |
| `Microsoft.Extensions.TimeProvider.Testing` | 10.11.1 | Wallet.Api.IntegrationTests | `FakeTimeProvider` (Principle III). Latest 10.x; 11.x is the .NET 11 train. |
| `Microsoft.AspNetCore.OpenApi` | 10.0.15 | Wallet.Api | OpenAPI document generation, `AddOpenApi`/`MapOpenApi`, transformers (FR-020, R17). 11.x targets .NET 11. Brings `Microsoft.OpenApi` 2.x transitively. |
| `Scalar.AspNetCore` | 3.4.4 | Wallet.Api | Scalar API reference UI, `MapScalarApiReference` (FR-020). Latest stable; targets net10.0 and net11.0, depends only on the shared framework. |
| `dotnet-ef` (local tool) | 10.0.15 | `.config/dotnet-tools.json` | Generates the migration (R4). |

No Respawn (R2), no `EFCore.NamingConventions` (R5), no assertion library (001 R-decision stands).
`Npgsql` is already transitive through the EF provider, and the test project uses it for catalog
queries and row counts.

## R15. OpenAPI document and Scalar UI in this feature (decided by the user, FR-020)

- **Decision**: Built-in ASP.NET Core 10 OpenAPI generation (`Microsoft.AspNetCore.OpenApi`
  10.0.15) produces one document named `v1`, OpenAPI 3.1 (the .NET 10 default), served by
  `MapOpenApi()` at `/openapi/v1.json`. `Scalar.AspNetCore` 3.4.4 serves the interactive reference
  at `/scalar` (its default route), loading `/openapi/v1.json` (Scalar's route pattern is set
  explicitly to the same pattern, so the two cannot drift). Both endpoints are excluded from the
  document itself. Document info: title `Wallet API`, version `v1`.
- **Rationale**: These are the brief's NFR choices ("OpenAPI document + Scalar UI"). Built-in
  generation needs no Swashbuckle and reads the minimal-API metadata directly. Constitution V ("the
  OpenAPI document matches the implemented contract") becomes testable: a contract test fetches the
  document and compares it with `contracts/accounts-api.md` (R17).
- **Alternatives considered**: Swashbuckle (a third-party generator; .NET 9+ templates dropped it).
  A hand-written YAML document (drifts from the code; the test would only check the file against
  itself). Swagger UI (the brief names Scalar).

## R16. Which environments expose the document and Scalar

- **Decision**: Typed options `ApiDocumentationOptions` (section `ApiDocumentation`, key
  `ApiDocumentation:Enabled`, `bool`; env var `ApiDocumentation__Enabled`), bound lazily and
  validated at start-up (Principle VI):
  - `src/Wallet.Api/appsettings.json`: `"ApiDocumentation": { "Enabled": false }`, the default for
    every environment, so production on AWS does not publish them unless an operator opts in.
  - `src/Wallet.Api/appsettings.Development.json` (new): `"Enabled": true`. `dotnet run` locally
    and `WebApplicationFactory` (which runs the host as `Development`) get both endpoints.
  - The Delivery feature's `docker-compose.yml` sets `ApiDocumentation__Enabled=true`, which meets
    the brief's Delivery check ("Scalar UI is reachable") whatever environment name compose uses.
    No compose file exists yet; this feature only records the variable to set.
  - When `Enabled` is false, neither `/openapi/v1.json` nor `/scalar` is mapped (404).
  - A value that is not a boolean (e.g. `maybe`) stops the host at start-up.
- **Rationale**: There is no authentication (brief: out of scope), so publishing the full API
  surface on the internet-facing load balancer is an explicit operator choice, not a default. A
  configuration flag beats an environment-name check (`IsDevelopment()`): compose and AWS can turn
  it on without pretending to be Development, which would also change other framework behaviour.
- **Alternatives considered**: Always on (simplest, but it publishes everything in production by
  default). Development only (fails the compose DoD unless compose runs as Development).

## R17. Making the OpenAPI document match the contract

The generator's defaults differ from `contracts/accounts-api.md` in several places. Each gap gets an
explicit fix, and the contract test (T033) pins the result.

| Gap with the default generator | Fix |
|---|---|
| Binding the Application `CreateAccountCommand` / returning `AccountDetails` would publish Application type names and nullability as the HTTP contract | Api-owned DTOs `CreateAccountRequest` and `AccountResponse` in `Wallet.Api/Accounts`. The endpoint maps request → command and `AccountDetails` → response. The Application layer stays free of HTTP and JSON concerns. |
| `ownerName` / `ownerDocument` must be accepted as null at runtime (the domain reports them as missing) but are required in the contract | `CreateAccountRequest` properties are `string?` and carry `[Required]` (`System.ComponentModel.DataAnnotations`, shared framework). The generator lists them in `required`. **No** `AddValidation()` is registered, so the attribute has no runtime effect, and validation stays in the domain (Principle II). |
| Response properties may not be listed in `required` | `AccountResponse` properties carry `[Required]` too, so the schema states that all five are always present. |
| `decimal` is described as `number`/`double`, and as `["number","string"]` under the web number-handling defaults | `NumberHandling = Strict` (R10) and `MoneySchemaTransformer` (`IOpenApiSchemaTransformer`): every `decimal` schema becomes `type: number`, `format: decimal`. |
| ProblemDetails schemas lack the `code` and `traceId` extensions | `ProblemDetailsSchemaTransformer`: the `ProblemDetails` and `HttpValidationProblemDetails` schemas gain `code` and `traceId` (both `string`, both required). |
| Error responses need declaring per operation | Endpoint metadata: POST `Produces<AccountResponse>(201)`, `ProducesValidationProblem(400)`, `ProducesProblem(409)`, `ProducesProblem(415)`, `ProducesProblem(500)`; GET `Produces<AccountResponse>(200)`, `ProducesProblem(404)`, `ProducesProblem(500)`. Problem responses use `application/problem+json`. Each operation has an `operationId` via `WithName` (`CreateAccount`, `GetAccount`) and a tag `Accounts`. |
| The 201 `Location` header is not described | `LocationHeaderOperationTransformer` (`IOpenApiOperationTransformer`) adds response header `Location` (`string`, `uri-reference`) to every 201 response. |
| Health probes are not minimal-API route handlers (`MapHealthChecks`), so ApiExplorer does not see them | `HealthEndpointsDocumentTransformer` (`IOpenApiDocumentTransformer`) adds `GET /health/live` (200 `text/plain`) and `GET /health/ready` (200 and 503 `text/plain`) using the path constants of `HealthCheckEndpoints`, tag `Health`. 001's probe behaviour is unchanged. |

- **Contract test strategy**: the integration test fetches `/openapi/v1.json` and parses it with
  `System.Text.Json` (no `Microsoft.OpenApi` reader dependency in tests), resolving `$ref`s through
  `components/schemas`. It asserts shapes and status codes, not schema component names, so
  renaming a C# type does not break it, but changing the contract does.
- **Rejected**: Replacing `MapHealthChecks` with minimal-API endpoints only to get them described
  (it changes 001's tested behaviour). XML-comment-driven descriptions (`GenerateDocumentationFile`
  is now on, but nothing in the contract depends on prose).

- **Timestamps in the document (added during implementation)**: because `createdAt` is written by the custom
  `UtcTimestampJsonConverter`, the generator could not infer its type and emitted only `format: date-time`.
  `TimestampSchemaTransformer` sets `type: string, format: date-time` for `DateTimeOffset` schemas, as the
  contract requires.

