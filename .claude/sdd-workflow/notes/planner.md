# planner: project notes (Ledger Wallet API)

## Stack and layout
- .NET 10, ASP.NET Core Minimal APIs, EF Core, PostgreSQL.
- Product docs: `docs/product_brief.md` (business rules BR-01..BR-11, API contract, schema, layout).
- Tasks name exact files under `src/Wallet.{Domain,Application,Infrastructure,Api}/...` and `tests/...`.

## Rules
- Every task names the BR-xx / principle it serves.
- Every money operation gets concurrency tests and idempotency-retry tests (Principle I, III).
- Time-dependent behaviour gets tests that use a FakeTimeProvider.
- Schema changes are new migrations; never plan an edit to an existing one.
- The closing "remove unused code" and "refactor duplication" tasks are Principle VII.
