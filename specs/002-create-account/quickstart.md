# Quickstart: Create Account validation

## Prerequisites

- .NET SDK 10.0.x, Docker running (Testcontainers), branch `002-create-account`.
- Local tools restored once: `dotnet tool restore` (installs `dotnet-ef` 10.0.15 from
  `.config/dotnet-tools.json`).

## 1. Build, with unused usings as errors (research R1)

```bash
dotnet build --nologo
```

Expected: 0 warnings, 0 errors.

One-off check that IDE0005 fires: add an unused `using System.Text;` to any file under `src/`, build,
and expect `error IDE0005: Using directive is unnecessary`. Revert the line. Generated files under
`src/Wallet.Infrastructure/Persistence/Migrations/` are exempt.

## 2. Test

```bash
time dotnet test --nologo --no-build
```

Expected: 0 failed; under 2 minutes (001 SC-004 budget). Filters for this feature's groups:

| Filter | Covers |
|---|---|
| `--filter "FullyQualifiedName~Wallet.Domain.Tests.Accounts"` | BR-06, BR-07 domain rules (SC-003) |
| `--filter "FullyQualifiedName~Persistence.AccountSchemaTests"` | migration and constraints |
| `--filter "FullyQualifiedName~Accounts"` | US1–US3 endpoints, concurrency (SC-002), logging |
| `--filter "FullyQualifiedName~Errors"` | 500 `INTERNAL_ERROR` |
| `--filter "FullyQualifiedName~OpenApi"` | OpenAPI document contract, Scalar, the documentation switch (FR-020) |

The concurrency test asserts 1 × 201 and 9 × 409 for each of several fresh CPFs; it has no sleeps.

## 3. Run locally

Start any PostgreSQL, then apply the migration and run the API (both commands ask for approval in
this repository's settings):

```bash
export ConnectionStrings__Wallet="Host=localhost;Port=5432;Database=wallet;Username=<user>;Password=<password>"
dotnet ef database update --project src/Wallet.Infrastructure --startup-project src/Wallet.Api --connection "$ConnectionStrings__Wallet"
dotnet run --project src/Wallet.Api
```

| Request | Expected |
|---|---|
| `curl -i -X POST <url>/api/v1/accounts -H 'Content-Type: application/json' -d '{"ownerName":"Maria Silva","ownerDocument":"52998224725"}'` | 201, `Location: /api/v1/accounts/<id>`, `"balance":0.0000` |
| the same request again | 409, `"code":"ACCOUNT_ALREADY_EXISTS"`, no id or name of the existing account |
| `curl -i <url>/api/v1/accounts/<id>` | 200, same body as the 201 |
| `curl -i <url>/api/v1/accounts/abc` | 404, `"code":"ACCOUNT_NOT_FOUND"` |
| POST with `{"ownerName":"","ownerDocument":"529.982.247-25"}` | 400, `"code":"VALIDATION_ERROR"`, `errors` has `ownerName` and `ownerDocument` |
| POST a valid body with `-H 'Content-Type: text/plain'` | 415, `"code":"UNSUPPORTED_MEDIA_TYPE"` |
| stop the database, then POST a new CPF | 500, `"code":"INTERNAL_ERROR"`, no host or exception text |

Every error has `Content-Type: application/problem+json` and a `traceId`. Application logs show
`Account <id> created` and never the CPF.

## 4. API documentation (FR-020)

The project has no launch profile, so `dotnet run` starts in **Production**, where the documentation is off.
Run it as Development, where `ApiDocumentation:Enabled` is `true`:

```bash
ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/Wallet.Api
```


| Request | Expected |
|---|---|
| `curl -i <url>/openapi/v1.json` | 200, OpenAPI 3.1 JSON with the four paths of [contracts/openapi.md](./contracts/openapi.md) |
| open `<url>/scalar` in a browser | the Scalar reference, listing Accounts and Health; "Try it" on POST creates an account |

Then turn the switch off: `ASPNETCORE_ENVIRONMENT=Development ApiDocumentation__Enabled=false dotnet run --project src/Wallet.Api`.
Both routes now answer 404. This is also the default outside Development (`appsettings.json`), including a
plain `dotnet run`.

## References

- [contracts/accounts-api.md](./contracts/accounts-api.md), [contracts/error-responses.md](./contracts/error-responses.md), [contracts/openapi.md](./contracts/openapi.md)
- [data-model.md](./data-model.md), [research.md](./research.md)
