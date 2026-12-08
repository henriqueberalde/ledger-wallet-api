# test-writer: project notes (Ledger Wallet API)

Covers domain unit tests, API integration tests against real PostgreSQL (Testcontainers),
concurrency tests and k6 scripts.

## Where tests go
- `tests/Wallet.Domain.Tests/`: pure domain rules, no I/O.
- `tests/Wallet.Api.IntegrationTests/`: HTTP through WebApplicationFactory + PostgreSQL
  from Testcontainers.
- `tests/load/`: k6 scripts.
- Run only your new tests with `dotnet test --filter <expr>`.

## Rules (from the constitution; the project's scan-cs hook checks some of them)
- Each test traces to a BR-xx. Put the ID in the test name or a trait.
- Boundaries, for example: BR-01 10.12345→10.1235 and 10.12344→10.1234;
  BR-02 0.00005 accepted and 0.00004 rejected; BR-03 balance exactly equal to the amount.
- Persistence, locking and concurrency go against real PostgreSQL. NEVER use
  `UseInMemoryDatabase`, SQLite, or a mocked `DbContext`.
- Concurrency tests fire N parallel requests and then assert the invariants: no lost or
  duplicated money, balance = SUM(ledger), balance ≥ 0, no deadlock.
- Idempotency tests: same key + same body moves money once and replays the response;
  same key + different body is rejected; a rejected request doesn't keep its key (BR-10).
- Time comes from `FakeTimeProvider`. Never use `Thread.Sleep`/`Task.Delay` to wait for time.
- Error assertions check status, ProblemDetails `code` and the presence of `traceId`.
