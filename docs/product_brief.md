# Wallet API — Requirements

A REST API (no frontend) for single-currency wallet accounts, deployed to AWS. It is a portfolio project, so the bar is production quality: money is never lost or duplicated under concurrent or retried requests, and automated and stress tests prove it.

### Features

1. Create account
2. Deposit
3. Withdraw
4. Transfer
5. Get the balance
6. History: the ledger of an account

### Non-functional requirements

| Area | Choice |
| --- | --- |
| Runtime | .NET 10 (LTS), ASP.NET Core Minimal APIs |
| Database | PostgreSQL |
| Data access | EF Core + migrations; raw SQL only for row-locking reads |
| Ids | UUID v7, generated in .NET with `Guid.CreateVersion7()` |
| Money | C# `decimal` and Postgres `numeric(19,4)`; no floating point |
| Time | UTC everywhere, read through an injected `TimeProvider` |
| API docs | OpenAPI document + Scalar UI |
| Errors | ProblemDetails (RFC 9457) with a domain `code` and `traceId` |
| Configuration | appsettings.json, overridable by environment variables; secrets never in the repo |
| Hosting | AWS: ECS on Fargate + RDS for PostgreSQL, provisioned with Terraform |
| Local run | Docker Compose (API + Postgres) |
| Messaging | None in v1; stress tests decide |
| Auth | None (out of scope) |

## Business rules

Every money operation either completes fully or changes nothing. Each rule is stated only here; other sections refer to it by ID.

| ID | Rule |
| --- | --- |
| BR-01 | Amounts are rounded to 4 decimal places, half away from zero (`MidpointRounding.AwayFromZero`): 10.12345 → 10.1235, 10.12344 → 10.1234. The rounded value is validated, stored and returned. |
| BR-02 | After rounding, a deposit, withdrawal or transfer amount must be at least 0.0001 (0.00005 → 0.0001 is accepted; 0.00004 is rejected). No maximum or daily limit. |
| BR-03 | A balance never goes below zero; a withdrawal or transfer larger than the balance is rejected. |
| BR-04 | A transfer to the same account is rejected. |
| BR-05 | One currency per deployment, set by `Currency:Code` (ISO 4217). The app refuses to start with an invalid code. Changing it on a database that has accounts is not supported. |
| BR-06 | An account has an owner name (1–200 characters) and a valid CPF (11 digits, valid check digits, stored digits only). One account per CPF. |
| BR-07 | Accounts start at 0.0000 and have no status: they cannot be blocked or closed. |
| BR-08 | Every balance change writes a ledger entry; a transfer writes two (TransferOut and TransferIn) in the same transaction. |
| BR-09 | Deposit, withdraw and transfer require an `Idempotency-Key` header (up to 100 characters). Within the retention window, a repeated key with the same request returns the original response and moves no money; with a different request it is rejected. After the window, the key counts as new. |
| BR-10 | A rejected request does not keep its key, so a retry with the same key is evaluated against the current state. |
| BR-11 | A deposit or withdrawal description is optional, up to 200 characters. |

## API

All routes live under `/api/v1` and exchange JSON with UTC ISO-8601 timestamps.

### Endpoints

| Method | Route | Idempotency-Key | Success |
| --- | --- | --- | --- |
| POST | /accounts | No | 201 Created + Location |
| GET | /accounts/{id} | No | 200 OK |
| GET | /accounts/{id}/balance | No | 200 OK |
| POST | /accounts/{id}/deposits | Required | 201 Created |
| POST | /accounts/{id}/withdrawals | Required | 201 Created |
| POST | /transfers | Required | 201 Created |
| GET | /accounts/{id}/transactions?limit=&cursor= | No | 200 OK |
| GET | /health/live, /health/ready | No | 200 OK |

History is newest first. `limit` defaults to `Pagination:DefaultLimit` and is capped at `Pagination:MaxLimit`; `nextCursor` is null on the last page.

### Examples

```json
POST /api/v1/accounts
{ "ownerName": "Maria Silva", "ownerDocument": "52998224725" }

201 Created
{ "id": "0193a1f2-...", "ownerName": "Maria Silva", "ownerDocument": "52998224725",
  "balance": 0.0000, "createdAt": "2026-12-07T15:00:00Z" }
```

Deposit (a withdrawal has the same shape):

```json
POST /api/v1/accounts/{id}/deposits
Idempotency-Key: 7d9f8c2e-1b4a-4c55-9e0f-2a6b3c4d5e6f
{ "amount": 150.2500, "description": "Salary" }

201 Created
{ "transactionId": "0193a1f3-...", "accountId": "0193a1f2-...", "type": "Deposit",
  "amount": 150.2500, "balanceAfter": 150.2500, "createdAt": "2026-12-07T15:01:00Z" }
```

```json
POST /api/v1/transfers
Idempotency-Key: 3c1e...
{ "fromAccountId": "0193a1f2-...", "toAccountId": "0193a1f9-...", "amount": 50.0000 }

201 Created
{ "transferId": "0193a1fa-...", "fromAccountId": "0193a1f2-...", "toAccountId": "0193a1f9-...",
  "amount": 50.0000, "createdAt": "2026-12-07T15:02:00Z" }
```

Balance: `asOf` is when the API read it, `lastUpdatedAt` is when it last changed.

```json
GET /api/v1/accounts/{id}/balance

200 OK
{ "accountId": "0193a1f2-...", "balance": 100.2500, "currency": "BRL",
  "asOf": "2026-12-07T15:03:00Z", "lastUpdatedAt": "2026-12-07T15:02:00Z" }
```

```json
GET /api/v1/accounts/{id}/transactions?limit=2

200 OK
{ "items": [
    { "id": "0193a1fb-...", "type": "TransferOut", "amount": 50.0000, "balanceAfter": 100.2500,
      "transferId": "0193a1fa-...", "description": null, "createdAt": "2026-12-07T15:02:00Z" },
    { "id": "0193a1f3-...", "type": "Deposit", "amount": 150.2500, "balanceAfter": 150.2500,
      "transferId": null, "description": "Salary", "createdAt": "2026-12-07T15:01:00Z" } ],
  "nextCursor": "0193a1f3-..." }
```

### Errors

Errors are ProblemDetails (`application/problem+json`) with a `code` and `traceId`; validation errors add `errors` per field.

| HTTP | code | When |
| --- | --- | --- |
| 400 | VALIDATION\_ERROR | Malformed request, BR-02, BR-06, BR-11, or `limit` out of range |
| 400 | IDEMPOTENCY\_KEY\_MISSING | BR-09: header missing or too long |
| 404 | ACCOUNT\_NOT\_FOUND | A referenced account does not exist |
| 409 | ACCOUNT\_ALREADY\_EXISTS | BR-06: the CPF already has an account |
| 415 | UNSUPPORTED\_MEDIA\_TYPE | A request body is not sent as `application/json` |
| 422 | INSUFFICIENT\_FUNDS | BR-03 |
| 422 | SAME\_ACCOUNT\_TRANSFER | BR-04 |
| 422 | IDEMPOTENCY\_KEY\_REUSED | BR-09: same key, different request, within the window |
| 500 | INTERNAL\_ERROR | Unexpected failure; no internal details exposed |

```json
POST /api/v1/accounts/{id}/deposits
Idempotency-Key: 9b2f...
{ "amount": 0.00004 }

400 Bad Request
{ "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "code": "VALIDATION_ERROR",
  "errors": { "amount": ["Amount must be at least 0.0001."] },
  "traceId": "00-..." }
```

## Data model

Four tables. Check constraints back up BR-02, BR-03, BR-04 and BR-06 at the database level; rounding (BR-01) is enforced in code only.

```sql
CREATE TABLE accounts (
    id             uuid PRIMARY KEY,
    owner_name     varchar(200)  NOT NULL,
    owner_document char(11)      NOT NULL,
    balance        numeric(19,4) NOT NULL DEFAULT 0 CHECK (balance >= 0),
    created_at     timestamptz   NOT NULL,
    updated_at     timestamptz   NOT NULL
);
CREATE UNIQUE INDEX ux_accounts_owner_document ON accounts (owner_document);

CREATE TABLE transfers (
    id              uuid PRIMARY KEY,
    from_account_id uuid NOT NULL REFERENCES accounts(id),
    to_account_id   uuid NOT NULL REFERENCES accounts(id),
    amount          numeric(19,4) NOT NULL CHECK (amount > 0),
    created_at      timestamptz   NOT NULL,
    CHECK (from_account_id <> to_account_id)
);

CREATE TABLE ledger_entries (
    id            uuid PRIMARY KEY,
    account_id    uuid NOT NULL REFERENCES accounts(id),
    type          varchar(20)   NOT NULL,   -- Deposit | Withdrawal | TransferIn | TransferOut
    amount        numeric(19,4) NOT NULL CHECK (amount > 0),
    balance_after numeric(19,4) NOT NULL CHECK (balance_after >= 0),
    transfer_id   uuid NULL REFERENCES transfers(id),
    description   varchar(200)  NULL,
    created_at    timestamptz   NOT NULL
);
CREATE INDEX ix_ledger_account_id_id ON ledger_entries (account_id, id DESC);

CREATE TABLE idempotency_keys (
    key             varchar(100) PRIMARY KEY,
    request_hash    char(64)     NOT NULL,  -- SHA-256 of method + route + body
    response_status int          NOT NULL,
    response_body   jsonb        NOT NULL,
    created_at      timestamptz  NOT NULL,
    expires_at      timestamptz  NOT NULL
);
CREATE INDEX ix_idempotency_keys_expires_at ON idempotency_keys (expires_at);
```

Ledger amounts are always positive; `type` gives the direction.

## Design

### Transactions and locking

Each money operation runs in one Read Committed transaction: lock the account rows, apply the rules in the domain, write the balance, ledger entries and idempotency record, then commit. Any exception rolls everything back.

```sql
SELECT * FROM accounts WHERE id = ANY(@ids) ORDER BY id FOR UPDATE;
```

- A transfer locks both rows in one statement ordered by id, so two opposite transfers cannot deadlock.
- Locks live in the database, so they hold across every API task.
- EF Core cannot express `FOR UPDATE`, so these reads use `FromSql`; all writes go through EF Core.
- Rounding uses `Math.Round(value, 4, MidpointRounding.AwayFromZero)`, never the overload without a mode, which uses ToEven.

### Balance and ledger

Ledger entries record every movement, and `accounts.balance` is a running total updated in the same transaction. A balance read is a single-row lookup, and the ledger can be replayed to audit it. Ledger ids are UUID v7, which sort by creation time and serve as the history cursor.

### Idempotency

- The key row is inserted inside the operation's transaction. A concurrent request with the same key waits on the primary key, then replays.
- A replay returns the stored `response_status` and `response_body`.
- Expiry uses `TimeProvider`, so tests control the clock. An expired row still in the table is deleted inside the transaction before the new insert.
- A hosted service deletes expired keys on a timer. Every API task runs it; duplicate deletes are harmless.
- A rejected request rolls back, which removes its key (BR-10).

### Invariants

The tests check these after any sequence of operations:

- Per account, `balance` = credits (Deposit, TransferIn) minus debits (Withdrawal, TransferOut).
- Per account, `balance >= 0`.
- A transfer never changes the total money across all accounts.
- Within its window, each Idempotency-Key moves money at most once.
- No two accounts share a CPF.

## Architecture and deployment

Four layers with dependencies pointing inward: Api → Application → Domain, and Infrastructure implements interfaces declared in Application. Domain has no framework dependencies.

```text
Wallet.sln
├─ src/
│  ├─ Wallet.Domain/           Account entity and its rules, LedgerEntry, Transfer, domain exceptions
│  ├─ Wallet.Application/      Use cases, DTOs, interfaces
│  ├─ Wallet.Infrastructure/   EF Core, migrations, locking reads, idempotency store and cleanup
│  └─ Wallet.Api/              Endpoints, validation, idempotency filter, ProblemDetails, OpenAPI, health checks
├─ tests/
│  ├─ Wallet.Domain.Tests/
│  ├─ Wallet.Api.IntegrationTests/
│  └─ load/                    k6 scripts
├─ deploy/                     Terraform
├─ .github/workflows/          CI/CD
├─ docker-compose.yml
└─ README.md
```

### Configuration

| Key | Default | Purpose |
| --- | --- | --- |
| `Currency:Code` | BRL | The deployment's currency (BR-05) |
| `Pagination:DefaultLimit` | 50 | History page size |
| `Pagination:MaxLimit` | 200 | Largest page allowed |
| `Idempotency:RetentionHours` | 24 | Retention window (BR-09) |
| `Idempotency:CleanupIntervalMinutes` | 60 | How often expired keys are deleted |

### AWS

| Component | Service |
| --- | --- |
| Container image | Amazon ECR |
| API | Amazon ECS on Fargate, 2+ tasks behind an Application Load Balancer that checks `/health/ready` |
| Database | Amazon RDS for PostgreSQL |
| Secrets | AWS Secrets Manager, injected as environment variables |
| Logs | Amazon CloudWatch; JSON logs, with id, type and amount for each money operation |
| Migrations | One-off pipeline step; applied on startup only in Development |
| CI/CD | GitHub Actions: build, test, push image, deploy |
| Infrastructure as code | Terraform with an S3 backend and state locking; `plan` on pull requests, `apply` on merge to main |

## Performance and scaling

v1 is synchronous with no message queue. k6 stress tests against AWS find the limits, with starting targets of p95 under 200 ms at 200 requests per second and an error rate under 0.1% (excluding expected 422s). Each run records requests per second, p95 and p99 latency, Postgres lock waits, CPU and connection pool use.

| Scenario | What it measures |
| --- | --- |
| Hot account: many withdrawals and deposits on one account | Row-lock contention |
| Spread load: random transfers across 10,000 accounts | Throughput when locks rarely collide |
| Opposite transfers A→B and B→A | No deadlocks |
| Read-heavy: balance and history | Index and pagination performance |
| Retries: repeated Idempotency-Keys | Replay cost and correctness |

Scaling steps, in order:

1. Fix what the tests point to: indexes, query plans, connection pool size.
2. Run more ECS tasks.
3. Use a larger RDS instance, or a read replica for balance and history.
4. Add a message queue (for example Amazon SQS) only if hot-account contention or write volume still misses the targets.

## Testing and definition of done

The project is done when every box is ticked and `dotnet test` passes against Postgres started by Testcontainers.

### Domain unit tests

- [ ] BR-01: 10.12345 → 10.1235 and 10.12344 → 10.1234
- [ ] BR-02: 0.0001 and 0.00005 accepted; 0.00004, zero and negative rejected
- [ ] BR-03: a withdrawal above the balance throws and leaves the balance unchanged
- [ ] BR-06: CPF check digits, wrong length and repeated digits (11111111111)

### API integration tests

- [ ] Every endpoint returns its documented status and body; ledger entries match
- [ ] Every error code in the API table is returned for its case, with nothing written
- [ ] BR-09: a replay returns the same response and moves money once; a different body returns 422; a missing key returns 400
- [ ] BR-09: a key replays at 23 hours and counts as new at 25 hours (FakeTimeProvider)
- [ ] BR-10: a request rejected with INSUFFICIENT\_FUNDS succeeds when retried with the same key after a deposit
- [ ] History is newest first, respects the limits, and walking `nextCursor` returns every entry once

### Concurrency tests

- [ ] 100 parallel withdrawals of 10.0000 from 500.0000: 50 succeed, 50 get INSUFFICIENT\_FUNDS, final balance 0.0000
- [ ] 100 parallel transfers A→B and B→A: no deadlock errors, and A + B keeps its total
- [ ] 20 parallel requests with the same Idempotency-Key produce one ledger entry
- [ ] 10 parallel creates with the same CPF produce one account and nine 409s
- [ ] The invariants in Design hold after every concurrency test

### Delivery

- [ ] `docker compose up` starts the API and Postgres, and Scalar UI is reachable
- [ ] The pipeline deploys to AWS, and `/health/ready` answers through the load balancer
- [ ] k6 has run against AWS, with results and the queue decision in the README
- [ ] The README covers how to run, the design decisions and example requests

## Out of scope

Authentication and authorization, multiple currencies at once, account status, limits and fees, interest, reversals and refunds, rate limiting, a frontend, and a message queue until stress tests show the need.

## Key decisions

| Decision | Why | Rejected alternative |
| --- | --- | --- |
| Ledger + balance column, updated in one transaction | Fast balance reads with a full audit trail | Balance only (no audit); ledger only (slow reads) |
| Pessimistic locking, rows locked in id order | Predictable under contention, no retries, no deadlocks | Optimistic locking (retry storms on hot accounts); atomic UPDATE (rules move into SQL) |
| Required Idempotency-Key with a 24-hour window | Safe client retries; the table stays small | No idempotency (double charges on retry) |
| Rejected requests do not keep their key | A rejected request moved no money, so re-evaluating a retry is safe | Storing errors (clients need a new key to retry) |
| Round half away from zero | The rounding people expect for money | Banker's rounding (the .NET default) |
| One account per CPF, no User entity | No auth, so no user model is needed | Users owning many accounts |
| UUID v7 ids | Sort by time and double as the history cursor | UUID v4 (random order); sequential integers |
| Layered architecture with a rich domain | Rules testable without a database | Logic in endpoints |
| ECS on Fargate + RDS | Shared connection pool, no cold starts, no servers to patch | Lambda (connection storms, cold starts); EC2 (patching, manual deploys) |
| Terraform | The most widely used infrastructure-as-code tool | AWS CDK |
| No message queue in v1, measured with k6 | Avoids complexity until measurements justify it; k6 thresholds fail a run that misses targets | SQS from day one; NBomber or JMeter |
| No authentication | Keeps the focus on the money logic | API key; JWT |
