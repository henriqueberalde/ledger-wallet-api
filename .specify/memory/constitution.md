# Ledger Wallet API Constitution

## Core Principles

### I. Money Integrity (NON-NEGOTIABLE)

- Each money operation is atomic: it completes fully or changes nothing.
- Money uses `decimal` / `numeric(19,4)`; floating point MUST NOT hold money.
- Rounding is 4 places, half away from zero, always with an explicit rounding mode.
- Every balance change writes a ledger entry in the same transaction; balance = ledger sum.
- Concurrent operations MUST NOT lose, duplicate or deadlock money (lock rows in a fixed order).
- Money-moving endpoints require an idempotency key; a retry moves money at most once.
- Rules the database can express are also enforced by database constraints.

### II. Layered Rich Domain and SOLID

- Dependencies point inward: Api → Application → Domain; Infrastructure implements
  Application interfaces.
- Api MAY reference Infrastructure only as the composition root, to register services at
  startup (e.g. `AddInfrastructure()` in `Program.cs`); endpoints and handlers depend only on
  Application abstractions.
- Domain MUST NOT reference frameworks or I/O libraries.
- Business rules live in the domain, never in endpoints, repositories or SQL.
- Follow SOLID; inject dependencies through abstractions.
- Keep units small: one responsibility per class, one task per function, one public type per file.

### III. Tests Against Real Infrastructure

- Every business rule has tests covering its boundary cases.
- Persistence, locking and concurrency are tested against real PostgreSQL (Testcontainers),
  never an in-memory provider or mocked `DbContext`: these behaviours only exist in the real
  database.
- Every money operation has concurrency tests that verify the invariants in Principle I.
- Time-dependent behaviour is tested with a controlled clock.

### IV. Production-Grade Code in English

- All code artifacts are in English: namespaces, types, members, variables, config keys,
  database objects, error codes, log messages and comments.
- Write production code, never demo or PoC code; concise is not the same as PoC.
- No swallowed exceptions, hard-coded values or stubs left in place of behaviour.

### V. REST Contract and Errors

- Follow REST conventions: plural resources, correct methods and status codes, `/api/v1` prefix.
- JSON payloads; timestamps in UTC ISO-8601.
- Errors are ProblemDetails (RFC 9457) with a stable domain `code` and a `traceId`.
- Errors MUST NOT expose internal details.
- The OpenAPI document matches the implemented contract.

### VI. Time and Configuration

- All times are UTC, read through an injected `TimeProvider`; never read the system clock
  directly.
- Configurable values live in `appsettings`, bound to typed options and overridable by
  environment variables; no magic numbers.
- Invalid configuration stops the application at startup.
- Secrets MUST NOT be committed.

### VII. Codebase Hygiene

- For each feature, remove unused or unreachable code (including `using` directives) in a
  separate commit.
- For each feature, refactor duplicated code in a separate commit.
- These commits MUST NOT change behaviour; tests pass before and after.

## Constraints

- PostgreSQL through EF Core; raw SQL only for row-locking reads.
- Migrations are immutable: never edit a committed migration; every change is a new one.

## Development Workflow

- Every feature, fix or refactoring starts on its own branch from `main`.
- Features follow Spec Kit: specify → plan → tasks → implement. Product context lives in
  `docs/product_brief.md`.
- Small commits, one per feature or feature stage.
- Merge only when the build succeeds, all tests pass and the Constitution Check is satisfied.

## Governance

- This constitution overrides any conflicting spec, plan or practice.
- Amendments go through a pull request that bumps the version: MAJOR removes or redefines a
  principle, MINOR adds one, PATCH clarifies wording.
- Every plan passes the Constitution Check; deviations are justified in Complexity Tracking.

**Version**: 1.0.1 | **Ratified**: 2026-12-08 | **Last Amended**: 2026-12-08
