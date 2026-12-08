# Data Model: Walking Skeleton

## Persistent entities

None. The spec says "This feature stores no business data". No tables and no migrations are
created. `WalletDbContext` has no entity sets. The first migration arrives with the "create
account" feature, as a new migration (Constraints: migrations are immutable).

## Configuration model

### DatabaseOptions (`src/Wallet.Infrastructure/Persistence/DatabaseOptions.cs`)

| Field | Source key | Env var | Rule | On violation |
|---|---|---|---|---|
| `ConnectionString` | `ConnectionStrings:Wallet` | `ConnectionStrings__Wallet` | MUST be non-null, non-empty and not whitespace-only | Host start throws `OptionsValidationException`. The message names `ConnectionStrings:Wallet` and never includes the value (FR-004, FR-003). |

- The value is never committed. No `src/**/appsettings*.json` contains a non-empty
  `ConnectionStrings` entry (FR-008, Principle VI).
- A syntactically valid but unreachable value (e.g. host `db.invalid`) is **accepted** at startup.
  Reachability is reported by readiness, not enforced at startup (spec Assumptions).

## Probe states

| Probe | Checks run | Database reachable | Database unreachable |
|---|---|---|---|
| `GET /health/live` | none | 200 `Healthy` | 200 `Healthy` |
| `GET /health/ready` | `database` (EF Core `CanConnectAsync`) | 200 `Healthy` | 503 `Unhealthy` |

The check runs on every request with no caching, so readiness follows the database's current state.

## Project-reference graph (FR-005)

| Project | Allowed ProjectReferences | Package/Framework references |
|---|---|---|
| Wallet.Domain | none | none |
| Wallet.Application | Wallet.Domain | none in this feature |
| Wallet.Infrastructure | Wallet.Application | EF Core/Npgsql, health checks, configuration/options (plan.md table) |
| Wallet.Api | Wallet.Application, Wallet.Infrastructure (composition root only; plan constitution 1.0.1, Principle II) | `Microsoft.AspNetCore.App` via Sdk.Web |
