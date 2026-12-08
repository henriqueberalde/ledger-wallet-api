---

description: "Task list for the Create Account feature"
---

# Tasks: Create Account

**Input**: Design documents from `/specs/002-create-account/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/accounts-api.md,
contracts/error-responses.md, contracts/openapi.md, quickstart.md

**Tests**: Required. The constitution (Principle III) and the agent workflow are test-first. Every
behaviour has a `[TEST]` task before its `[IMPL]` task.

**Organization**: Setup (hygiene and tooling), two foundational groups (domain rules; schema and
migration), one group per user story (US1, US2, US3), the API documentation group (FR-020), then
validation and the two Principle VII closing groups. Each group is a `[TEST]` set followed by its
`[IMPL]` set.

## Format: `- [ ] [ID] [P?] [Story?] [TEST|IMPL] (owner) Description`

- **[P]**: can run in parallel (different files, no dependency on an incomplete task)
- **[US1]/[US2]/[US3]**: user story from spec.md
- **[TEST]**: written by the **test-writer** (write scope `tests/`)
- **[IMPL]**: written by the **implementer** (write scope `src/*`, `Wallet.sln`, `Directory.Build.props`,
  `Directory.Packages.props`, `docker-compose.yml`, `specs/*/tasks.md`), except T002 and T003, which
  only the **main session** can write (plan.md, workflow deviation 1)
- Tests carry `[Trait("Requirement", "<id>")]` with BR-06/BR-07, FR-xxx, SC-xxx, `USn-ASm` or the
  spec's `Edge-Case-*` names.
- Test data isolation (research R2): every database-writing test uses `TestCpf` / `TestOwnerName`.
  Only one test (T018 a) uses the literal `52998224725`. No assertion counts the whole `accounts` table.
- Never use `UseInMemoryDatabase`, SQLite, a mocked `DbContext`, `Thread.Sleep` or `Task.Delay`.

---

## Phase 1: Setup — unused usings fail the build, EF tooling (Group 0)

**Purpose**: Enable IDE0005 first, so every file written later is held to it (research R1), and
provide the `dotnet-ef` tool for the migration (research R4).

- [X] T001 [TEST] (test-writer) Create `tests/Wallet.Api.IntegrationTests/Architecture/CodeStyleConfigurationTests.cs` (uses the existing `RepositoryRoot`). Assert:
  - (a) `Directory.Build.props` sets `EnforceCodeStyleInBuild` to `true` and `GenerateDocumentationFile` to `true`, and its `NoWarn` contains `CS1591`;
  - (b) the root `.editorconfig` has `root = true` and, in a section whose glob matches `*.cs`, `dotnet_diagnostic.IDE0005.severity` set to `warning` or `error`;
  - (c) `.editorconfig` has a section for `src/Wallet.Infrastructure/Persistence/Migrations/*.cs` with `generated_code = true`;
  - (d) `.config/dotnet-tools.json` pins tool `dotnet-ef` at version `10.0.15`.

  Expected **red** (files and properties missing). Serves Principle VII and research R1/R4.
- [X] T002 [IMPL] (main session) Create the root `.editorconfig`: `root = true`; `[*.cs]` with `dotnet_diagnostic.IDE0005.severity = warning`; `[src/Wallet.Infrastructure/Persistence/Migrations/*.cs]` with `generated_code = true`. File: `.editorconfig`. No agent scope covers it. Depends on T001. Serves Principle VII and research R1.
- [X] T003 [IMPL] (main session) Create the local tool manifest with `dotnet new tool-manifest` and `dotnet tool install dotnet-ef --version 10.0.15`. File: `.config/dotnet-tools.json`. Depends on T001. Serves research R4.
- [X] T004 [IMPL] (implementer) Build settings and package versions:
  - `Directory.Build.props`: add `EnforceCodeStyleInBuild=true`, `GenerateDocumentationFile=true` and `NoWarn` = `$(NoWarn);CS1591`. Add **no** item of any kind: `ProjectReferenceTests` forbids `PackageReference`, `GlobalPackageReference` and `ProjectReference` there.
  - `Directory.Packages.props`: add `PackageVersion`s, exactly:
    - `Microsoft.EntityFrameworkCore.Design` 10.0.15
    - `Microsoft.AspNetCore.OpenApi` 10.0.15
    - `Scalar.AspNetCore` 3.4.4
    - `Microsoft.Extensions.DependencyInjection.Abstractions` 10.0.15
    - `Microsoft.Extensions.Logging.Abstractions` 10.0.15
    - `Microsoft.Extensions.TimeProvider.Testing` 10.11.1

    No 11.x versions.
  - Remove any IDE0005 hit under `src/**/*.cs`.
  - Prove the rule fires: add an unused `using System.Text;` to `src/Wallet.Api/Program.cs`, build, see `IDE0005`, then revert.
  - Report whether the build shows IDE0005 errors under `tests/` (for T005).

  Depends on T002. Serves Principle VII and research R1/R14.
- [X] T005 [TEST] (test-writer) Remove every IDE0005 hit that `dotnet build --nologo` reports under `tests/**/*.cs`. This is a no-op if T004 reported none. Then `dotnet build --nologo` has 0 warnings and `dotnet test --nologo --no-build` is fully green, T001 included. Depends on T002, T003 and T004. Serves Principle VII.

**Checkpoint**: The build fails on any unused `using`. All 001 tests and T001 pass.

---

## Phase 2: Foundational — domain rules BR-06 / BR-07 (Group 1)

**Purpose**: `Account`, `OwnerName` and `Cpf` with every boundary case, without I/O. Every user story needs them.

### Tests (test-writer)

- [X] T006 [P] [TEST] (test-writer) Create `tests/Wallet.Domain.Tests/Accounts/CpfTests.cs` (trait `BR-06`, `SC-003`, `FR-005`). Cases:
  - **Accepted**: `52998224725`, `11144477735`, `00000000191` (leading zeros kept). `Value` equals the input exactly.
  - **Rejected, with failure message `Owner document must be a valid CPF of exactly 11 digits.`**:
    - wrong first check digit `52998224715`; wrong second check digit `52998224724`;
    - lengths 10 (`5299822472`) and 12 (`529982247250`);
    - letters (`5299822472a`);
    - punctuation `529.982.247-25`;
    - leading or trailing space (` 52998224725`, `52998224725 `);
    - inner space;
    - Arabic-Indic or full-width digits of a valid CPF;
    - **all ten** repeated-digit values `00000000000`…`99999999999` (theory) (Edge-Case-CpfRepeatedDigits, Edge-Case-CpfFormatting).
  - **Rejected with `Owner document is required.`**: null and `""`.
  - `Parse` returns the value for a valid CPF and throws `DomainValidationException` with one failure whose `Field` is `OwnerDocument` for an invalid one.

  Expected **red** (types missing; the test project does not compile).
- [X] T007 [P] [TEST] (test-writer) Create `tests/Wallet.Domain.Tests/Accounts/OwnerNameTests.cs` (trait `BR-06`, `FR-004`, `FR-018`, `Edge-Case-NameBoundaries`, `Edge-Case-NameNonAscii`, `Edge-Case-NameControlCharacters`). Rule quoted from data-model.md: "after trimming, length in **Unicode code points** is 1–200; the trimmed value contains no Unicode control character (category `Cc`)". Cases:
  - **Accepted**: 1 and 200 code points.
  - **Rejected** with `Owner name must be at most 200 characters.`: 201 code points.
  - **Rejected** with `Owner name is required.`: null, `""`, `"   "`, and tabs/newlines only.
  - **Trimming**: `"  Maria Silva  "` is stored as `"Maria Silva"`; 200 letters surrounded by spaces is accepted; inner double spaces and case are kept.
  - **Non-ASCII**: `"João Conceição"` is returned unchanged.
  - **Code points**: 199 letters + one emoji (a surrogate pair) is accepted; 200 letters + one emoji is rejected.
  - **FR-018**: names with U+0000, `\t`, `\n` or U+007F between letters are rejected with `Owner name must not contain control characters.` (theory).
  - `Parse` throws `DomainValidationException` with `Field` = `OwnerName` for an invalid value.

  Expected **red**.
- [X] T008 [P] [TEST] (test-writer) Create `tests/Wallet.Domain.Tests/Accounts/AccountTests.cs` (trait `BR-06`, `BR-07`, `FR-002`, `FR-003`, `US1-AS2`, `US1-AS5`). `Account.Open(name, cpf, now)` with explicit `DateTimeOffset` instants (no clock). Cases:
  - **BR-07**: `Balance` is exactly `0.0000m`.
  - **Timestamps**: `CreatedAt == UpdatedAt` = `now` truncated to whole milliseconds and in UTC (`2026-12-07T15:00:00.1234567Z` → `.123`; an input with offset `-03:00` comes back as the same instant with offset zero).
  - **Id**: `Id.Version == 7`, and the id's embedded Unix-millisecond timestamp equals `CreatedAt`.
  - **Ordering**: an account opened 1 ms later has an id that sorts after the first (canonical lowercase strings, ordinal comparison).
  - **Failures**: an invalid name plus an invalid CPF throws one `DomainValidationException` with exactly two failures, fields `OwnerName` and `OwnerDocument`; a single invalid field gives exactly one failure.
  - The stored name is the trimmed name.

  Expected **red**.

### Implementation (implementer)

- [X] T009 [IMPL] (implementer) Create `src/Wallet.Domain/Common/ValidationFailure.cs` (`sealed record ValidationFailure(string Field, string Message)`) and `src/Wallet.Domain/Common/DomainValidationException.cs` (`IReadOnlyList<ValidationFailure> Failures`; it requires at least one failure, and its message never contains submitted values). Signatures as in plan.md. Depends on T006–T008 being red. Serves BR-06 and research R8.
- [X] T010 [P] [IMPL] (implementer) Create `src/Wallet.Domain/Accounts/Cpf.cs` per data-model.md "Cpf": `Length = 11`, `TryCreate`, `Parse`. Use ASCII digits only (`'0'`–`'9'`, not `char.IsDigit`); reject a digit repeated 11 times; mod-11 check digits with weights 10→2 and 11→2, where a remainder below 2 gives 0. No trimming or stripping. Use the exact messages from the data-model table. BCL only. Makes T006 green. Depends on T009. Serves BR-06, FR-005 and SC-003.
- [X] T011 [P] [IMPL] (implementer) Create `src/Wallet.Domain/Accounts/OwnerName.cs` per data-model.md "OwnerName": `MaxLength = 200`; `Trim()` first, then count code points with `EnumerateRunes().Count()` (1–200), then reject any Unicode `Cc` control character in the trimmed value (FR-018); `TryCreate`, `Parse`; exact messages. Makes T007 green. Depends on T009. Serves BR-06, FR-004, FR-018 and research R7.
- [X] T012 [IMPL] (implementer) Create `src/Wallet.Domain/Accounts/Account.cs`:
  - Properties `Id`, `OwnerName`, `OwnerDocument` (`Cpf`), `Balance`, `CreatedAt`, `UpdatedAt` with private setters, plus a private parameterless constructor for EF materialisation. No EF reference.
  - `static Account Open(string? ownerName, string? ownerDocument, DateTimeOffset now)` collects the failures of both fields (field names `nameof(OwnerName)` and `nameof(OwnerDocument)`) and throws one `DomainValidationException`.
  - Converts `now` to UTC and truncates it to milliseconds; `Id = Guid.CreateVersion7(createdAt)`; `Balance = 0.0000m`; `UpdatedAt = CreatedAt`.

  Makes T008 green; `DomainDependencyTests` stays green. Depends on T010 and T011. Serves BR-06, BR-07, FR-002, FR-003 and research R11.

**Checkpoint**: `dotnet test tests/Wallet.Domain.Tests` is green (SC-003).

---

## Phase 3: Foundational — schema, first migration, test database harness (Group 2)

**Purpose**: The `accounts` table from the brief, created by a generated migration that the test
fixture applies (research R3–R5).

### Tests (test-writer)

- [X] T013 [TEST] (test-writer) Harness, with no assertions of its own:
  - `tests/Wallet.Api.IntegrationTests/Support/PostgreSqlContainerFixture.cs`: after `StartAsync`, build a `WalletDbContext` with `UseNpgsql(ConnectionString)` and `await Database.MigrateAsync()` (research R3). Every instance migrates, including the dedicated one in `ReadinessTests`.
  - `tests/Wallet.Api.IntegrationTests/Support/TestCpf.cs`: `Next()` returns a fresh valid CPF from a process-wide `Interlocked` counter. It computes the check digits itself (independent of production `Cpf`) and skips repeated-digit values and `52998224725`. `NextWithWrongCheckDigit()` returns a fresh 11-digit value with a wrong second check digit.
  - `tests/Wallet.Api.IntegrationTests/Support/TestOwnerName.cs`: `Next()` returns a fresh name of at most 200 characters (fixed prefix + counter); `NextTooLong()` returns a fresh 201-character name that starts with a unique marker.
  - `tests/Wallet.Api.IntegrationTests/Support/AccountRows.cs`: parameterised Npgsql queries `CountByOwnerDocumentAsync`, `CountByOwnerNameAsync` (exact, for `TestOwnerName.Next()` names), `CountByOwnerNamePrefixAsync` (only for the `NextTooLong()` marker), `DuplicateOwnerDocumentsAsync` (owner documents with more than one row) and `NegativeBalanceCountAsync` (plan Complexity Tracking #1).

  Depends on T012. Serves Principle III and research R2/R3.
- [X] T014 [TEST] (test-writer) Create `tests/Wallet.Api.IntegrationTests/Persistence/AccountSchemaTests.cs` (trait `BR-06`, `BR-03`, `FR-008`, Principle I), against the shared migrated container:
  - (a) Columns, from `information_schema.columns`, quoted from data-model.md: `id uuid NOT NULL`; `owner_name varchar(200) NOT NULL`; `owner_document char(11) NOT NULL`; `balance numeric(19,4) NOT NULL DEFAULT 0`; `created_at timestamptz NOT NULL`; `updated_at timestamptz NOT NULL`. No other columns.
  - (b) Unique index `ux_accounts_owner_document` on `(owner_document)`, and primary key `pk_accounts`.
  - (c) Check constraints `ck_accounts_balance_non_negative`, `ck_accounts_owner_document_digits` and `ck_accounts_owner_name_not_blank` exist.
  - (d) Inside transactions that are **always rolled back**: a second insert with the same fresh CPF fails with SqlState 23505 on `ux_accounts_owner_document`; balance `-0.0001` fails with 23514 on `ck_accounts_balance_non_negative`; owner_document `5299822472a` fails with 23514 on `ck_accounts_owner_document_digits`; owner_name `'   '` fails with 23514 on `ck_accounts_owner_name_not_blank`.
  - (e) `WalletDbContext.Database.HasPendingModelChanges()` is false.

  Expected **red** for (a)–(d) (no table). (e) is green until T015 (plan, workflow deviation 4). Depends on T013.

### Implementation (implementer)

- [X] T015 [IMPL] (implementer) EF Core mapping and design-time support:
  - `src/Wallet.Infrastructure/Persistence/Configurations/AccountConfiguration.cs` (`IEntityTypeConfiguration<Account>`, constants `TableName = "accounts"` and `OwnerDocumentUniqueIndexName = "ux_accounts_owner_document"`). Map exactly data-model.md "Persistence": table `accounts`; key `pk_accounts`; `id` `ValueGeneratedNever`; `owner_name` `varchar(200)` with a conversion through `OwnerName.Value` / `OwnerName.Parse`; `owner_document` `char(11)` fixed-length with a conversion through `Cpf.Value` / `Cpf.Parse`; `balance` `numeric(19,4)` with default `0`; `created_at`/`updated_at` `timestamptz`; the unique index; check constraints `ck_accounts_balance_non_negative` (`balance >= 0`), `ck_accounts_owner_document_digits` (`owner_document ~ '^[0-9]{11}$'`) and `ck_accounts_owner_name_not_blank` (`btrim(owner_name) <> ''`).
  - `src/Wallet.Infrastructure/Persistence/WalletDbContext.cs`: add `DbSet<Account> Accounts` and `OnModelCreating` with `ApplyConfigurationsFromAssembly`.
  - `src/Wallet.Infrastructure/Persistence/WalletDesignTimeDbContextFactory.cs`: `UseNpgsql()` with no connection string.
  - `src/Wallet.Api/Wallet.Api.csproj`: add `PackageReference` `Microsoft.EntityFrameworkCore.Design` with `PrivateAssets=all`.

  Depends on T014 being red. Serves BR-06, Principle I (database constraints) and research R4/R5.
- [X] T016 [IMPL] (implementer) Generate the migration. **Do not hand-write or hand-edit it.** From the repository root run `dotnet tool restore`, then `dotnet ef migrations add CreateAccounts --project src/Wallet.Infrastructure --startup-project src/Wallet.Api --output-dir Persistence/Migrations`. This command needs the user's approval (ask rule). If approval is unavailable, stop and report, and the main session runs the same command (plan, workflow deviation 3).
  - Output: `src/Wallet.Infrastructure/Persistence/Migrations/<timestamp>_CreateAccounts.cs`, `<timestamp>_CreateAccounts.Designer.cs` and `WalletDbContextModelSnapshot.cs`.
  - Check with `dotnet ef migrations script` that the SQL matches data-model.md. If it does not, fix T015's configuration, delete the three **uncommitted** generated files and generate again. Never use `migrations remove` (denied). After commit the migration is immutable (`guard-migrations.sh`).
  - `dotnet build` is clean (the folder is `generated_code`, so IDE0005 does not report there), and T014 plus the whole suite is green.

  Depends on T015. Serves the Constraints (migrations) and research R4.

**Checkpoint**: The suite is green against the migrated schema; `HasPendingModelChanges` is false.

---

## Phase 4: User Story 1 — Open an account for a person (Priority: P1) 🎯 MVP (Group 3)

**Goal**: `POST /api/v1/accounts` returns 201 with `Location` and the account. Invalid input gets
400 `VALIDATION_ERROR` listing every field; a non-JSON body gets 415 `UNSUPPORTED_MEDIA_TYPE`;
unexpected failures get 500 `INTERNAL_ERROR`. This group also builds the shared error and JSON
infrastructure.

**Independent Test**: `CreateAccountTests`, `CreateAccountValidationTests`, `InternalErrorTests` and `AccountLoggingTests`.

### Tests for User Story 1 (test-writer)

- [X] T017 [US1] [TEST] (test-writer) Support, with no assertions of its own:
  - `tests/Wallet.Api.IntegrationTests/Wallet.Api.IntegrationTests.csproj`: add `PackageReference` `Microsoft.Extensions.TimeProvider.Testing`.
  - `Support/AccountsContract.cs`: literal route `/api/v1/accounts`; codes `VALIDATION_ERROR`, `ACCOUNT_NOT_FOUND`, `ACCOUNT_ALREADY_EXISTS`, `UNSUPPORTED_MEDIA_TYPE`, `INTERNAL_ERROR`; field keys `ownerName`, `ownerDocument`, `body`; media types `application/json` and `application/problem+json`. Never reference production constants.
  - `Support/ProblemDetailsAssert.cs`: asserts status, `application/problem+json`, `code`, a non-empty `traceId` and `status`; optionally the exact set of `errors` keys. Returns the parsed body.
  - `Support/CapturingLoggerProvider.cs` and `Support/CapturedLogEntry.cs` (one public type per file): thread-safe capture of level, category, formatted message, state key/values and exception text.
  - `Support/WalletApiFactory.cs`: keep the existing three modes, and add the ability to:
    - replace `TimeProvider` with a given instance and add a logger provider (`ConfigureTestServices` / `ConfigureLogging`);
    - set the host environment (`UseEnvironment`);
    - override extra configuration keys.

  Depends on T016. Serves Principle III and FR-012.
- [X] T018 [P] [US1] [TEST] (test-writer) Create `tests/Wallet.Api.IntegrationTests/Accounts/CreateAccountTests.cs`:
  - (a) US1-AS1 / FR-001 / FR-009 / FR-014 / FR-015 / FR-021, with `FakeTimeProvider` at `2026-12-07T15:00:00Z`: POST `{"ownerName":"Maria Silva","ownerDocument":"52998224725"}` (**the only use of this literal CPF**) → 201. `Location` = `/api/v1/accounts/{id}`. Body: `id` is a version-7 GUID; `ownerName` `Maria Silva`; `ownerDocument` `52998224725`; the raw JSON text of `balance` is exactly `0.0000`; `createdAt` is exactly `2026-12-07T15:00:00.000Z`; there is no `status` or `updatedAt` member. The database has exactly 1 row for that CPF, with balance 0.0000.
  - (b) US1-AS2 / FR-002: create two accounts with fresh CPFs, advancing the fake clock 1 ms in between; the ids differ, and the second sorts after the first (lowercase canonical strings, ordinal).
  - (c) Edge-Case-UnknownFields: extra `"balance": 100`, `"id": "<some guid>"` and `"createdAt": "2000-01-01T00:00:00Z"` → 201 with balance `0.0000`, a server id different from the supplied one, and `createdAt` from the fake clock.
  - (d) Edge-Case-NameNonAscii / FR-004: `"  João Conceição  "` → 201 with `ownerName` `João Conceição`; a 200-character fresh name → 201.
  - (e) FR-021: with the fake clock at `2026-12-07T15:00:00.1234567Z`, `createdAt` is `2026-12-07T15:00:00.123Z`.

  Expected **red** (404). Depends on T017.
- [X] T019 [P] [US1] [TEST] (test-writer) Create `tests/Wallet.Api.IntegrationTests/Accounts/CreateAccountValidationTests.cs` (FR-006, FR-012, FR-018, FR-019, SC-004). Every case asserts the problem through `ProblemDetailsAssert` and that **nothing was written for the test's own markers** (research R2: `CountByOwnerDocumentAsync(freshCpf) == 0` and/or `CountByOwnerNameAsync(name) == 0` for a `Next()` name, or `CountByOwnerNamePrefixAsync(marker) == 0` only for a `NextTooLong()` marker).

  **400 `VALIDATION_ERROR`, each with the exact `errors` key set:**
  - US1-AS3: name `""`, `"   "`, missing, or 201 characters (fresh `NextTooLong`), each with a fresh valid CPF → key `ownerName` only.
  - Edge-Case-NameControlCharacters / FR-018: a fresh name with an embedded `\n` (and one with `\u0000`) plus a fresh valid CPF → key `ownerName` only.
  - US1-AS4, with a fresh name: CPF missing; 10 digits; 12 digits; with a letter; fresh wrong check digit (`TestCpf.NextWithWrongCheckDigit`); `11111111111` → key `ownerDocument` only.
  - Edge-Case-CpfFormatting: `529.982.247-25` and ` 52998224725` → key `ownerDocument`.
  - US1-AS5: invalid name (`NextTooLong`) plus a fresh wrong-check-digit CPF → keys exactly `ownerName` and `ownerDocument`.
  - Edge-Case-CpfNotString: `"ownerDocument": 52998224725` (a JSON number) with a fresh name → key `ownerDocument`.
  - US1-AS6, each with `Content-Type: application/json` → key `body`: invalid JSON (a truncated object containing a fresh name), a JSON array containing a fresh CPF, a JSON string whose text is a fresh CPF, `null`, and an empty body. `null` and the empty body carry no data an account could be built from, so those two cases assert the response only.
  - An **empty** body with **no** `Content-Type` → 400, key `body` (the framework skips the content-type check without a body; contracts/accounts-api.md).

  **415 `UNSUPPORTED_MEDIA_TYPE` (FR-019, Edge-Case-NonJsonContentType)**, no `errors` member, `detail` `The request body must be sent as application/json.`:
  - a valid JSON body (fresh name and CPF) sent as `text/plain` → 415;
  - the same body sent with **no** `Content-Type` header → 415.

  **Production host**, `WalletApiFactory` with environment `Production`, proving `ThrowOnBadRequest` is set explicitly (research R9): invalid JSON → 400 `VALIDATION_ERROR` key `body`; `text/plain` → 415 `UNSUPPORTED_MEDIA_TYPE`.

  Expected **red** (404). Depends on T017.
- [X] T020 [P] [US1] [TEST] (test-writer) Create `tests/Wallet.Api.IntegrationTests/Errors/InternalErrorTests.cs` (FR-013, Edge-Case-DatabaseUnavailable). With `UnreachableDatabase.ConnectionString`, POST a valid fresh account → 500 with `INTERNAL_ERROR`, `traceId` present, no `detail` and no `errors`. The raw body contains none of `db.invalid`, `Host=`, `Npgsql`, `Exception`, `SELECT`, `INSERT` or `at Wallet.` (a stack frame). Expected **red** (404). Depends on T017.
- [X] T021 [P] [US1] [TEST] (test-writer) Create `tests/Wallet.Api.IntegrationTests/Accounts/AccountLoggingTests.cs` (FR-016), using `CapturingLoggerProvider`:
  - (a) a successful create with a fresh CPF leaves at least one Information entry whose message contains the new account id, and **no** captured entry contains the CPF in its message, state values or exception text;
  - (b) a 400 with a fresh valid CPF and an invalid name leaves no entry containing the CPF.

  Expected **red** (404). Depends on T017.

### Implementation for User Story 1 (implementer)

- [X] T022 [US1] [IMPL] (implementer) Application layer:
  - `src/Wallet.Application/Wallet.Application.csproj`: add `PackageReference`s `Microsoft.Extensions.DependencyInjection.Abstractions` and `Microsoft.Extensions.Logging.Abstractions`.
  - `src/Wallet.Application/Accounts/IAccountRepository.cs` (`AddAsync` only for now).
  - `src/Wallet.Application/Accounts/CreateAccountCommand.cs` and `src/Wallet.Application/Accounts/AccountDetails.cs` (with `From(Account)`).
  - `src/Wallet.Application/Accounts/CreateAccountHandler.cs`: reads `TimeProvider.GetUtcNow()` once, calls `Account.Open`, `AddAsync`, and logs `Account {AccountId} created` at Information with **no CPF or name** (FR-016).
  - `src/Wallet.Application/ApplicationServiceCollectionExtensions.cs`: `AddApplication()` registers the handler (scoped) and `TryAddSingleton(TimeProvider.System)`.

  Depends on T018–T021 being red. Serves FR-001, FR-002, FR-016, Principle VI and research R11/R13.
- [X] T023 [US1] [IMPL] (implementer) Create `src/Wallet.Infrastructure/Persistence/AccountRepository.cs` (`AddAsync` = `Add` + `SaveChangesAsync`; no pre-check, no raw SQL) and register `IAccountRepository` → `AccountRepository` (scoped) in `src/Wallet.Infrastructure/InfrastructureServiceCollectionExtensions.cs`. Never enable sensitive-data logging, and never add `Include Error Detail` (research R13). Depends on T022. Serves FR-001 and FR-016.
- [X] T024 [P] [US1] [IMPL] (implementer) JSON converters:
  - `src/Wallet.Api/Json/MoneyJsonConverter.cs` (`JsonConverter<decimal>`): write a JSON number with exactly 4 fraction digits, using invariant culture and never `double`; throw `InvalidOperationException` when the value has more than 4 decimal places, without rounding; read with `GetDecimal()`.
  - `src/Wallet.Api/Json/UtcTimestampJsonConverter.cs` (`JsonConverter<DateTimeOffset>`): write `yyyy-MM-ddTHH:mm:ss.fffZ` from the UTC instant, invariant culture, exactly 3 fractional digits.

  Depends on T018 being red. Serves FR-014, FR-021, Principle I/V and research R10.
- [X] T025 [P] [US1] [IMPL] (implementer) Error infrastructure, exactly per `contracts/error-responses.md`:
  - `src/Wallet.Api/Errors/ErrorCodes.cs`, including `UNSUPPORTED_MEDIA_TYPE`.
  - `src/Wallet.Api/Errors/WalletProblemDetails.cs`: `Validation`, `AccountNotFound`, `AccountAlreadyExists`, `UnsupportedMediaType` and `InternalError`, with fixed titles and details.
  - `src/Wallet.Api/Errors/ProblemDetailsExceptionHandler.cs` (`IExceptionHandler`):
    - `DomainValidationException` → 400 with `errors` keyed by camelCase field;
    - `BadHttpRequestException` with `StatusCode == StatusCodes.Status415UnsupportedMediaType` → **415** `UNSUPPORTED_MEDIA_TYPE` (decide on the status code, never on the message text; never turn it into 400);
    - any other `BadHttpRequestException` → 400; key from the inner `JsonException.Path` (`$.x` → `x`, camelCase), else `body`;
    - any other exception → 500, logged at Error, with no detail.

    The handler writes through `IProblemDetailsService`.

  Depends on T019 and T020 being red. Serves FR-006, FR-012, FR-013, FR-019 and research R8/R9.
- [X] T026 [US1] [IMPL] (implementer) HTTP contract types and wiring:
  - `src/Wallet.Api/Accounts/CreateAccountRequest.cs` (`[Required] string?` properties, `ToCommand()`; **no** `AddValidation()`) and `src/Wallet.Api/Accounts/AccountResponse.cs` (`[Required]` on all five properties, `From(AccountDetails)`), per data-model.md "HTTP contract types".
  - `src/Wallet.Api/ApiServiceCollectionExtensions.cs`, `AddWalletApi()`:
    - `ConfigureHttpJsonOptions` with both converters and `NumberHandling = JsonNumberHandling.Strict`;
    - `Configure<RouteHandlerOptions>(ThrowOnBadRequest = true)`;
    - `AddProblemDetails` whose `CustomizeProblemDetails` always sets `traceId` (`Activity.Current?.Id ?? TraceIdentifier`);
    - `AddExceptionHandler<ProblemDetailsExceptionHandler>`.
  - `src/Wallet.Api/Accounts/AccountEndpoints.cs`: `RoutePrefix = "/api/v1/accounts"` and `MapAccountEndpoints`, with POST binding `CreateAccountRequest` → `TypedResults.Created($"{RoutePrefix}/{id}", AccountResponse)`.
  - `src/Wallet.Api/Program.cs`: `AddApplication()`, `AddInfrastructure()`, `AddWalletApi()`, `UseExceptionHandler()` as the first middleware, `MapHealthCheckEndpoints()`, `MapAccountEndpoints()`.

  Makes T018–T021 green; the 001 tests stay green. Depends on T023, T024 and T025. Serves FR-001, FR-009, FR-015, FR-019 and Principle II (composition root only; HTTP types in Api).

**Checkpoint**: US1 works; `dotnet test` is fully green.

---

## Phase 5: User Story 2 — One account per CPF (Priority: P1) (Group 4)

**Goal**: A duplicate CPF gets 409 `ACCOUNT_ALREADY_EXISTS`, sequentially and under concurrency, and
the existing account is not revealed.

**Independent Test**: `DuplicateAccountTests` and `ConcurrentCreateAccountTests`.

### Tests for User Story 2 (test-writer)

- [X] T027 [P] [US2] [TEST] (test-writer) Create `tests/Wallet.Api.IntegrationTests/Accounts/DuplicateAccountTests.cs`:
  - (a) US2-AS1 / FR-007 / SC-004: create with a fresh CPF and name A (201), then the same CPF with name B → 409 `ACCOUNT_ALREADY_EXISTS` via `ProblemDetailsAssert`. `CountByOwnerDocumentAsync(cpf) == 1`, and the stored row still has name A and balance 0.0000.
  - (b) US2-AS3 / FR-017: the 409 body does not contain the first account's id or name A.

  Also extend `tests/Wallet.Api.IntegrationTests/Accounts/AccountLoggingTests.cs` with case (c) FR-016: a 409 leaves no captured entry containing the CPF.

  Expected **red** (500 today: the unique violation is not mapped). Depends on T026.
- [X] T028 [P] [US2] [TEST] (test-writer) Create `tests/Wallet.Api.IntegrationTests/Support/AccountInvariants.cs` (`AssertHoldAsync`, global: `DuplicateOwnerDocumentsAsync` is empty and `NegativeBalanceCountAsync == 0`) and `tests/Wallet.Api.IntegrationTests/Accounts/ConcurrentCreateAccountTests.cs`:
  - (a) US2-AS2 / FR-008 / SC-002 / Edge-Case-ConcurrentDuplicate: for each of 5 fresh CPFs, start 10 POSTs (distinct fresh names, same CPF) released together by one `TaskCompletionSource` gate, then `Task.WhenAll`. Exactly 1 × 201, 9 × 409 with `ACCOUNT_ALREADY_EXISTS`, and no other status (no 500). `CountByOwnerDocumentAsync == 1`.
  - (b) 10 parallel creates with 10 distinct fresh CPFs → 10 × 201 (no false conflicts).
  - After each: `AccountInvariants.AssertHoldAsync`, plus balance 0.0000 for the accounts this test created (SC-005).

  No sleeps or polling. Expected **red** (losers get 500). Depends on T026.

### Implementation for User Story 2 (implementer)

- [X] T029 [US2] [IMPL] (implementer) Map the unique violation:
  - Create `src/Wallet.Domain/Accounts/AccountAlreadyExistsException.cs` (the message has no CPF, id or name; it keeps the inner exception).
  - In `src/Wallet.Infrastructure/Persistence/AccountRepository.cs`, catch `DbUpdateException` whose inner exception is a `PostgresException` with `SqlState == PostgresErrorCodes.UniqueViolation` **and** `ConstraintName == AccountConfiguration.OwnerDocumentUniqueIndexName`, and throw `AccountAlreadyExistsException`; anything else propagates. **No pre-check query.**
  - In `src/Wallet.Api/Errors/ProblemDetailsExceptionHandler.cs`, map `AccountAlreadyExistsException` → `WalletProblemDetails.AccountAlreadyExists()` (409), without logging an error.

  Makes T027 and T028 green. Depends on T027 and T028 being red. Serves BR-06, FR-007, FR-008, FR-017 and research R6.

**Checkpoint**: US1 and US2 pass. SC-002 holds on every run.

---

## Phase 6: User Story 3 — Read an account (Priority: P2) (Group 5)

**Goal**: `GET /api/v1/accounts/{id}` returns the same representation as create; an unknown or
non-GUID id gets 404 `ACCOUNT_NOT_FOUND`.

**Independent Test**: `GetAccountTests`.

### Tests for User Story 3 (test-writer)

- [X] T030 [US3] [TEST] (test-writer) Create `tests/Wallet.Api.IntegrationTests/Accounts/GetAccountTests.cs`:
  - (a) US3-AS1 / FR-010 / SC-001 / FR-021: create with a fresh CPF, then GET by the returned id **and** by following `Location` → 200 each time, with a JSON body equal to the 201 body (compare the raw JSON text, so `balance` `0.0000` and `createdAt` match exactly).
  - (b) US3-AS2 / FR-011: GET a fresh `Guid.CreateVersion7()` → 404 `ACCOUNT_NOT_FOUND` via `ProblemDetailsAssert`.
  - (c) US3-AS3: GET `/api/v1/accounts/abc` → 404 `ACCOUNT_NOT_FOUND`.

  Also extend `tests/Wallet.Api.IntegrationTests/Errors/InternalErrorTests.cs`: a GET with `UnreachableDatabase.ConnectionString` → 500 `INTERNAL_ERROR` with no internals (FR-013).

  - (corrupt row, added after the Group 2 review, research R7) insert with raw SQL a row whose `owner_document` is 11 digits with a wrong check digit (passes the database checks), then `GET` it: 500 `INTERNAL_ERROR`, and neither the body nor the captured logs contain that CPF.

  Expected **red** (405 or 404 without a problem body). Depends on T029.

### Implementation for User Story 3 (implementer)

- [X] T031 [US3] [IMPL] (implementer) Domain and application:
  - Create `src/Wallet.Domain/Accounts/AccountNotFoundException.cs` (`Guid AccountId`).
  - Add `FindByIdAsync` to `src/Wallet.Application/Accounts/IAccountRepository.cs`.
  - Create `src/Wallet.Application/Accounts/GetAccountHandler.cs` (throws `AccountNotFoundException` when the account is absent; returns `AccountDetails.From`).
  - Register it in `src/Wallet.Application/ApplicationServiceCollectionExtensions.cs`.

  Depends on T030 being red. Serves FR-010 and FR-011.
- [X] T032 [US3] [IMPL] (implementer) Infrastructure and API:
  - `src/Wallet.Infrastructure/Persistence/AccountRepository.cs`: `FindByIdAsync`, an `AsNoTracking` primary-key lookup.
  - `src/Wallet.Api/Accounts/AccountEndpoints.cs`: GET `"/{id}"` with a **string** parameter (no `:guid` constraint). If `Guid.TryParse` fails, return `WalletProblemDetails.AccountNotFound()`; otherwise call the handler and return `AccountResponse.From`.
  - `src/Wallet.Api/Errors/ProblemDetailsExceptionHandler.cs`: map `AccountNotFoundException` → 404.

  Makes T030 green. Depends on T031. Serves FR-010, FR-011, SC-001 and research R12.

**Checkpoint**: All three stories pass. `dotnet test --nologo --no-build` is fully green.

---

## Phase 7: API documentation — OpenAPI document and Scalar UI (FR-020) (Group 6)

**Goal**: `/openapi/v1.json` describes the account and health endpoints exactly as in
`contracts/accounts-api.md` and `contracts/openapi.md`, and `/scalar` serves the interactive
reference. Both are behind `ApiDocumentation:Enabled` (research R15–R17).

**Independent Test**: `OpenApiDocumentTests` and `ApiDocumentationAvailabilityTests`.

### Tests (test-writer)

- [X] T033 [P] [TEST] (test-writer) Create `tests/Wallet.Api.IntegrationTests/Support/OpenApiDocumentReader.cs` (loads the document as `JsonDocument`, resolves `#/components/schemas/...` `$ref`s, and treats a schema `type` as a set because OpenAPI 3.1 allows a string or an array). Create `tests/Wallet.Api.IntegrationTests/OpenApi/OpenApiDocumentTests.cs` (trait `FR-020`, Principle V), with the default (Development) factory and the shared container. Fetch `/openapi/v1.json` and assert, quoting `contracts/openapi.md`:
  - (a) `info.title` `Wallet API`, `info.version` `v1`; the `paths` keys are **exactly** `/api/v1/accounts`, `/api/v1/accounts/{id}`, `/health/live`, `/health/ready`.
  - (b) POST `/api/v1/accounts`:
    - `operationId` `CreateAccount`, tag `Accounts`;
    - required request body with `application/json`, whose schema has properties `ownerName` and `ownerDocument` (types include `string`), both in `required`;
    - responses exactly {201, 400, 409, 415, 500};
    - 201 has `application/json` with the Account schema and a `Location` header;
    - 400 has `application/problem+json` with a schema containing `errors`, `code` and `traceId`;
    - 409, 415 and 500 have `application/problem+json` with a schema whose properties include `code` and `traceId`, both required.
  - (c) GET `/api/v1/accounts/{id}`: `operationId` `GetAccount`, tag `Accounts`; path parameter `id`, required, type `string`; responses exactly {200, 404, 500}; 200 has `application/json` with the Account schema; 404 and 500 have the problem schema as in (b).
  - (d) Account schema: properties exactly `id` (`string`/`uuid`), `ownerName` (`string`), `ownerDocument` (`string`), `balance` (type set exactly {`number`}, format `decimal`), `createdAt` (`string`/`date-time`); all five required.
  - (e) `/health/live` GET has 200 `text/plain`; `/health/ready` GET has 200 and 503 `text/plain`; both tagged `Health`.

  Expected **red** (404: no document). Depends on T032.
- [X] T034 [P] [TEST] (test-writer) Create `tests/Wallet.Api.IntegrationTests/OpenApi/ApiDocumentationAvailabilityTests.cs` (trait `FR-020`, Principle VI):
  - (a) Default (Development) factory: `/openapi/v1.json` → 200 `application/json`; `/scalar` → 200 `text/html`, and the body references `/openapi/v1.json`.
  - (b) Configuration override `ApiDocumentation:Enabled` = `false`: both routes → 404.
  - (c) Configuration override `ApiDocumentation:Enabled` = `maybe`: the host fails to start (an exception from creating the client; accept `InvalidOperationException` or `OptionsValidationException`, plus the disposed-container race documented in `DatabaseConfigurationTests`).
  - (d) Committed defaults, read from the files: `src/Wallet.Api/appsettings.json` has `ApiDocumentation:Enabled` = `false`, and `src/Wallet.Api/appsettings.Development.json` has `true`.

  Expected **red** for (a), (c) and (d); (b) may be green (nothing mapped yet; plan, workflow deviation 4). Depends on T032.

### Implementation (implementer)

- [X] T035 [IMPL] (implementer) Documentation switch and endpoints:
  - `src/Wallet.Api/Wallet.Api.csproj`: add `PackageReference`s `Microsoft.AspNetCore.OpenApi` and `Scalar.AspNetCore`.
  - `src/Wallet.Api/Documentation/ApiDocumentationOptions.cs` (`SectionName = "ApiDocumentation"`, `bool Enabled`).
  - `src/Wallet.Api/Documentation/ApiDocumentationServiceCollectionExtensions.cs`, `AddApiDocumentation()`: options `BindConfiguration` + `ValidateOnStart`; `AddOpenApi("v1")` with info title `Wallet API`, version `v1`.
  - `src/Wallet.Api/Documentation/ApiDocumentationEndpoints.cs`, `MapApiDocumentation()`: if `Enabled`, `MapOpenApi("/openapi/{documentName}.json")` and `MapScalarApiReference("/scalar")` with the OpenAPI route pattern set to the same constant; else map nothing.
  - `src/Wallet.Api/appsettings.json`: add `"ApiDocumentation": { "Enabled": false }`. Create `src/Wallet.Api/appsettings.Development.json` with `"ApiDocumentation": { "Enabled": true }` only (**no `ConnectionStrings`**).
  - `src/Wallet.Api/Program.cs`: `AddApiDocumentation()` and `MapApiDocumentation()`.

  Makes T034 green. Depends on T033 and T034 being red. Serves FR-020, Principle VI and research R15/R16.
- [X] T036 [P] [IMPL] (implementer) OpenAPI transformers, registered in `AddApiDocumentation()` (`src/Wallet.Api/Documentation/ApiDocumentationServiceCollectionExtensions.cs`):
  - (added during implementation) `src/Wallet.Api/Documentation/TimestampSchemaTransformer.cs`: the custom `UtcTimestampJsonConverter` made the generator emit `createdAt` as `format: date-time` with no `type`; this transformer restores `type: string, format: date-time` for `DateTimeOffset` (research R17).
  - `src/Wallet.Api/Documentation/MoneySchemaTransformer.cs`: every `decimal` schema becomes `type: number`, `format: decimal`.
  - `src/Wallet.Api/Documentation/ProblemDetailsSchemaTransformer.cs`: the `ProblemDetails` and `HttpValidationProblemDetails` schemas gain required string properties `code` and `traceId`.
  - `src/Wallet.Api/Documentation/LocationHeaderOperationTransformer.cs`: adds a `Location` header (`string`, `uri-reference`) to every 201 response.
  - `src/Wallet.Api/Documentation/HealthEndpointsDocumentTransformer.cs`: adds GET `/health/live` (200 `text/plain`) and GET `/health/ready` (200 and 503 `text/plain`), tag `Health`, using the `HealthCheckEndpoints` path constants. **Do not** change `MapHealthChecks`.

  Depends on T035. Serves FR-020, Principle I/V and research R17.
- [X] T037 [P] [IMPL] (implementer) Endpoint metadata in `src/Wallet.Api/Accounts/AccountEndpoints.cs`, per `contracts/openapi.md`:
  - group tag `Accounts`;
  - POST: `WithName("CreateAccount")`, `Produces<AccountResponse>(201)`, `ProducesValidationProblem(400)`, `ProducesProblem(409)`, `ProducesProblem(415)`, `ProducesProblem(500)`;
  - GET: `WithName("GetAccount")`, `Produces<AccountResponse>(200)`, `ProducesProblem(404)`, `ProducesProblem(500)`.

  No behaviour change: T018–T032 stay green. Together with T036, makes T033 green. Depends on T035. Serves FR-020 and Principle V.

**Checkpoint**: The OpenAPI document matches the contracts; Scalar is reachable when enabled.

---

## Phase 8: Polish and Principle VII closing tasks

- [X] T038 [IMPL] (implementer) Run `specs/002-create-account/quickstart.md` sections 1, 2 and 4:
  - `dotnet build --nologo` with 0 warnings, and the IDE0005 one-off check (reverted);
  - `time dotnet test --nologo --no-build` under 2 minutes with 0 failures;
  - `docker ps -a --filter "label=org.testcontainers=true"` shows no container left;
  - `dotnet run` and open `/scalar`.

  Report the timings. This task changes no files. Depends on T036 and T037.

**Closing task 1 of 2: remove unused code (one commit; Principle VII; no behaviour change; build and tests green before and after)**

- [X] T039 [P] [IMPL] (implementer) Remove unused or unreachable code under `src/` and in `Directory.Packages.props`: unreferenced members, unused parameters, and any `PackageVersion` that no project references. IDE0005 already enforces `using` directives. Files: `src/**/*.cs` (**excluding** `src/Wallet.Infrastructure/Persistence/Migrations/`, which is immutable), `src/**/*.csproj`, `Directory.Packages.props`. Depends on T038.
- [X] T040 [P] [TEST] (test-writer) Remove unused or unreachable code under `tests/`: unused helpers in `Support/`, unused `WalletApiFactory` modes, and unused `AccountRows`/`AccountsContract`/`OpenApiDocumentReader` members. Files: `tests/**/*.cs`, `tests/**/*.csproj`. Depends on T038.

**Closing task 2 of 2: refactor duplication (separate commit; Principle VII; no behaviour change; build and tests green before and after)**

- [X] T041 [P] [IMPL] (implementer) Refactor duplicated code under `src/`. Candidates:
  - the exception → problem mapping in `src/Wallet.Api/Errors/ProblemDetailsExceptionHandler.cs` and the GET non-GUID path in `src/Wallet.Api/Accounts/AccountEndpoints.cs` (both must go through `WalletProblemDetails`);
  - the repeated problem metadata in `AccountEndpoints.cs`;
  - `TryCreate`/`Parse` symmetry in `src/Wallet.Domain/Accounts/Cpf.cs` and `OwnerName.cs`.

  Files: `src/**/*.cs`, excluding `Migrations/`. Depends on T039 and T040.
- [X] T042 [P] [TEST] (test-writer) Refactor duplicated code under `tests/`. Candidates:
  - (from the Group 5 review) the `PostAsync` helper repeated in GetAccountTests, AccountLoggingTests and other files; the "500 without internals" assertion block repeated in InternalErrorTests (POST and GET cases).
  - repeated POST/GET helpers and factory/client creation in `tests/Wallet.Api.IntegrationTests/Accounts/*.cs`, `Errors/*.cs` and `OpenApi/*.cs`;
  - repeated "nothing written" assertions;
  - repeated forbidden-fragment checks shared with `Health/ReadinessTests.cs`;
  - the start-up-failure assertion shared with `Configuration/DatabaseConfigurationTests.cs`.

  Files: `tests/**/*.cs`. Depends on T039 and T040.

---

## Dependencies & Execution Order

### Ordered task list

| # | ID | Kind | Owner | Depends on |
|---|---|---|---|---|
| 1 | T001 | TEST | test-writer | none |
| 2 | T002 | IMPL | main session | T001 (red) |
| 3 | T003 | IMPL | main session | T001 (red) |
| 4 | T004 | IMPL | implementer | T002 |
| 5 | T005 | TEST | test-writer | T002, T003, T004 |
| 6 | T006 | TEST | test-writer | T005 |
| 7 | T007 | TEST | test-writer | T005 |
| 8 | T008 | TEST | test-writer | T005 |
| 9 | T009 | IMPL | implementer | T006, T007, T008 (red) |
| 10 | T010 | IMPL | implementer | T009 |
| 11 | T011 | IMPL | implementer | T009 |
| 12 | T012 | IMPL | implementer | T010, T011 |
| 13 | T013 | TEST | test-writer | T012 |
| 14 | T014 | TEST | test-writer | T013 |
| 15 | T015 | IMPL | implementer | T014 (red) |
| 16 | T016 | IMPL | implementer (main session if approval is unavailable) | T015 |
| 17 | T017 | TEST | test-writer | T016 |
| 18 | T018 | TEST | test-writer | T017 |
| 19 | T019 | TEST | test-writer | T017 |
| 20 | T020 | TEST | test-writer | T017 |
| 21 | T021 | TEST | test-writer | T017 |
| 22 | T022 | IMPL | implementer | T018–T021 (red) |
| 23 | T023 | IMPL | implementer | T022 |
| 24 | T024 | IMPL | implementer | T018 (red) |
| 25 | T025 | IMPL | implementer | T019, T020 (red) |
| 26 | T026 | IMPL | implementer | T023, T024, T025 |
| 27 | T027 | TEST | test-writer | T026 |
| 28 | T028 | TEST | test-writer | T026 |
| 29 | T029 | IMPL | implementer | T027, T028 (red) |
| 30 | T030 | TEST | test-writer | T029 |
| 31 | T031 | IMPL | implementer | T030 (red) |
| 32 | T032 | IMPL | implementer | T031 |
| 33 | T033 | TEST | test-writer | T032 |
| 34 | T034 | TEST | test-writer | T032 |
| 35 | T035 | IMPL | implementer | T033, T034 (red) |
| 36 | T036 | IMPL | implementer | T035 |
| 37 | T037 | IMPL | implementer | T035 |
| 38 | T038 | IMPL | implementer | T036, T037 |
| 39 | T039 | IMPL | implementer | T038 |
| 40 | T040 | TEST | test-writer | T038 |
| 41 | T041 | IMPL | implementer | T039, T040 |
| 42 | T042 | TEST | test-writer | T039, T040 |

### Agent groups (CLAUDE.md workflow)

| Group | test-writer | implementer / main session | Reviewer, then commit |
|---|---|---|---|
| 0 Setup (IDE0005, dotnet-ef) | T001, then T005 | main: T002, T003; implementer: T004 | commit |
| 1 Domain rules | T006–T008 | T009–T012 | commit |
| 2 Schema and migration | T013–T014 | T015–T016 | commit (the migration is immutable from here on) |
| 3 US1 | T017–T021 | T022–T026 | commit |
| 4 US2 | T027–T028 | T029 | commit |
| 5 US3 | T030 | T031–T032 | commit |
| 6 API documentation (FR-020) | T033–T034 | T035–T037 | commit |
| 7 Validation | none | T038 | no commit (no file changes) |
| 8 Cleanup | T040 | T039 | **one** commit "remove unused code" |
| 9 Refactor | T042 | T041 | **one** commit "refactor duplication" |

### Story dependencies

- Setup → Domain rules → Schema: these block every story.
- **US1** builds the endpoint and the shared error/JSON infrastructure (including 415).
- **US2** depends on US1: it needs POST, and it adds the 409 mapping in files US1 created.
- **US3** depends on US1 (it reads accounts that POST creates). It is independent of US2 but runs after it because both edit `AccountRepository.cs` and `ProblemDetailsExceptionHandler.cs`.
- **API documentation** depends on US1–US3: it describes every operation and its responses, including 409 (US2) and GET (US3).

### Parallel opportunities

- T002 with T003 (main session). T006, T007 and T008. T010 with T011.
- T018–T021 (different files, after T017). T024 with T025 (different files). T027 with T028.
- T033 with T034. T036 with T037 (different files, after T035).
- T039 with T040. T041 with T042.

## Parallel Example: User Story 1

```text
Task: "T018 CreateAccountTests in tests/Wallet.Api.IntegrationTests/Accounts/CreateAccountTests.cs"
Task: "T019 CreateAccountValidationTests in tests/Wallet.Api.IntegrationTests/Accounts/CreateAccountValidationTests.cs"
Task: "T020 InternalErrorTests in tests/Wallet.Api.IntegrationTests/Errors/InternalErrorTests.cs"
Task: "T021 AccountLoggingTests in tests/Wallet.Api.IntegrationTests/Accounts/AccountLoggingTests.cs"
```

## Implementation Strategy

1. Setup (T001–T005): unused usings fail the build before any new code exists.
2. Domain rules (T006–T012), then the schema and the generated migration (T013–T016).
3. **MVP**: US1 (T017–T026): accounts can be opened, with validation, 415 and error infrastructure.
4. US2 (T027–T029): uniqueness under concurrency.
5. US3 (T030–T032): read by id.
6. API documentation (T033–T037): OpenAPI and Scalar, checked against the contracts.
7. Validate (T038), then the two Principle VII commits (T039–T040, T041–T042).

## Notes

- No NuGet package outside the plan.md table may be added without the user's approval.
- The migration is generated (T016) and never edited after commit; `guard-migrations.sh` blocks edits to committed `Migrations/*.cs`.
- D1–D4 are confirmed by the user (plan.md "Decisions"): D1 → T007, T011, T019; D2 (415) → T019, T025; D3 (OpenAPI and Scalar) → T033–T037; D4 → T018, T024.
- Guard tests possibly green on first run: T014(e) until T015, T034(b) (plan, workflow deviation 4). All other tests must start red.
- The future Delivery feature's `docker-compose.yml` must set `ApiDocumentation__Enabled=true` (research R16).
