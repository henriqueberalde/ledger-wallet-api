# Contract: OpenAPI document and Scalar UI (FR-020)

## Endpoints (research R15, R16)

| Route | Served when | Response |
|---|---|---|
| `GET /openapi/v1.json` | `ApiDocumentation:Enabled` is `true` | 200, `application/json`, OpenAPI 3.1 document |
| `GET /scalar` | `ApiDocumentation:Enabled` is `true` | 200, `text/html`; the Scalar reference, loading `/openapi/v1.json` |
| either | `ApiDocumentation:Enabled` is `false` (the `appsettings.json` default) | 404 |

`ApiDocumentation:Enabled` is `true` in `appsettings.Development.json` and is set by environment
variable `ApiDocumentation__Enabled=true` in the future docker-compose file.

## Document content

- `info.title` = `Wallet API`, `info.version` = `v1`.
- `paths` has **exactly** these keys: `/api/v1/accounts`, `/api/v1/accounts/{id}`, `/health/live`,
  `/health/ready`. The documentation endpoints themselves are not described.

| Path | Method | operationId | Tag | Request body | Responses (status → content type → schema) |
|---|---|---|---|---|---|
| `/api/v1/accounts` | post | `CreateAccount` | `Accounts` | required; `application/json` → CreateAccountRequest | 201 → `application/json` → Account, header `Location`; 400 → `application/problem+json` → ValidationProblem; 409, 415, 500 → `application/problem+json` → Problem |
| `/api/v1/accounts/{id}` | get | `GetAccount` | `Accounts` | none; path parameter `id` (`string`, required) | 200 → `application/json` → Account; 404, 500 → `application/problem+json` → Problem |
| `/health/live` | get | none | `Health` | none | 200 → `text/plain` |
| `/health/ready` | get | none | `Health` | none | 200, 503 → `text/plain` |

No other status codes are listed for these operations.

## Schemas (after resolving `$ref`; component names are not part of the contract)

| Schema | Properties | Required |
|---|---|---|
| CreateAccountRequest | `ownerName` (type includes `string`), `ownerDocument` (type includes `string`) | `ownerName`, `ownerDocument` |
| Account | `id` (`string`, `uuid`), `ownerName` (`string`), `ownerDocument` (`string`), `balance` (`number`, `decimal`, not `string`), `createdAt` (`string`, `date-time`); no other properties | all five |
| Problem | `type`, `title`, `status`, `detail`, `code` (`string`), `traceId` (`string`) | `code`, `traceId` |
| ValidationProblem | Problem's properties plus `errors` (object of string arrays) | `code`, `traceId` |
