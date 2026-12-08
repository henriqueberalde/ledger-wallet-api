# Quickstart: Walking Skeleton validation

## Prerequisites

- .NET SDK 10.0.x (local: 10.0.115)
- Docker running (Testcontainers starts PostgreSQL)
- A clean checkout of branch `001-walking-skeleton`

## 1. Build (US3 AS1, SC-001)

From the repository root:

```bash
dotnet build --nologo
```

Expected: `Build succeeded`, 0 warnings, 0 errors (warnings are errors via `Directory.Build.props`).

## 2. Test (US3 AS2, SC-001, SC-004)

```bash
time dotnet test --nologo --no-build
```

Expected:
- Both `Wallet.Domain.Tests` and `Wallet.Api.IntegrationTests` run, with 0 failed.
- Wall-clock time under 2 minutes (SC-004), including the image pull on a warm Docker cache.

Afterwards, confirm the run cleaned up its database:

```bash
docker ps -a --filter "label=org.testcontainers=true"
```

Expected: no PostgreSQL container left from the run. Ryuk may take a few seconds to exit.

## 3. Run locally and probe (US1, US2)

Supply the connection string through the environment (never commit it, FR-008). Use any reachable
PostgreSQL, for example a throwaway container started by hand:

```bash
export ConnectionStrings__Wallet="Host=localhost;Port=5432;Database=wallet;Username=<user>;Password=<password>"
dotnet run --project src/Wallet.Api
```

In another shell (use the URL printed by `dotnet run`):

| Request | Expected |
|---|---|
| `curl -i <url>/health/live` | `200` `Healthy` |
| `curl -i <url>/health/ready` | `200` `Healthy` while the database is up |
| stop the database, then `curl -i <url>/health/ready` | `503` `Unhealthy`, no host or exception text |
| `curl -i <url>/health/live` with the database stopped | `200` `Healthy` |
| `curl -i <url>/health/other` | `404` |

## 4. Missing configuration (FR-004)

```bash
unset ConnectionStrings__Wallet
dotnet run --project src/Wallet.Api
```

Expected: the process exits at startup with an `OptionsValidationException` that names
`ConnectionStrings:Wallet`.

## References

- Contract: [contracts/health-endpoints.md](./contracts/health-endpoints.md)
- Configuration and probe states: [data-model.md](./data-model.md)
