# Contract: Accounts endpoints

Base path `/api/v1`. JSON in and out. No authentication. No `Idempotency-Key` (brief: API table).
Error bodies are described in [error-responses.md](./error-responses.md). The OpenAPI description
of these endpoints is in [openapi.md](./openapi.md); the contract test (T033) checks the generated
document against this file.

## POST /api/v1/accounts

Creates an account (FR-001, FR-009). OpenAPI `operationId`: `CreateAccount`, tag `Accounts`.

### Request

`Content-Type: application/json`. A body sent with any other content type, or with none, is refused
with 415 (FR-019).

| Field | JSON type | Required | Rule |
|---|---|---|---|
| `ownerName` | string | yes | 1–200 characters after trimming leading/trailing white space; no control characters (FR-004, FR-018) |
| `ownerDocument` | string | yes | valid CPF, exactly 11 ASCII digits, nothing else (FR-005, Clarifications) |

- Property names are matched case-insensitively (System.Text.Json web defaults).
- Unknown fields are ignored. `id`, `balance`, `createdAt` in the request have no effect
  (Edge-Case-UnknownFields).
- `ownerDocument` sent as a JSON number is a validation error (Edge-Case-CpfNotString).

```json
{ "ownerName": "Maria Silva", "ownerDocument": "52998224725" }
```

### Responses

| Status | When | Body |
|---|---|---|
| 201 Created | account created | Account (below); header `Location: /api/v1/accounts/{id}` |
| 400 Bad Request | any invalid field; body not valid JSON, not an object, `null`, or empty | `VALIDATION_ERROR` problem with `errors` |
| 409 Conflict | the CPF already has an account, including the losers of a concurrent race | `ACCOUNT_ALREADY_EXISTS` problem; no existing id or name (FR-017) |
| 415 Unsupported Media Type | a body is sent with a `Content-Type` that is not JSON (e.g. `text/plain`), or with no `Content-Type` | `UNSUPPORTED_MEDIA_TYPE` problem (FR-019) |
| 500 Internal Server Error | unexpected failure (e.g. database unreachable) | `INTERNAL_ERROR` problem, no internals |

An **empty** body with no `Content-Type` carries nothing to classify. The framework skips the
content-type check and reports a missing body: 400 `VALIDATION_ERROR`, key `body` (research R9).

```json
201 Created
Location: /api/v1/accounts/0193a1f2-7c1e-7b3a-9d4e-5f6a7b8c9d0e
Content-Type: application/json; charset=utf-8

{ "id": "0193a1f2-7c1e-7b3a-9d4e-5f6a7b8c9d0e", "ownerName": "Maria Silva",
  "ownerDocument": "52998224725", "balance": 0.0000, "createdAt": "2026-12-07T15:00:00.000Z" }
```

## GET /api/v1/accounts/{id}

Reads one account (FR-010). OpenAPI `operationId`: `GetAccount`, tag `Accounts`. Path parameter
`id`: string, required.

| Status | When | Body |
|---|---|---|
| 200 OK | an account has this id | Account (below), identical to the create response (SC-001) |
| 404 Not Found | no account has this id, or `{id}` is not a GUID (e.g. `abc`) | `ACCOUNT_NOT_FOUND` problem |
| 500 Internal Server Error | unexpected failure | `INTERNAL_ERROR` problem |

## Account representation

| Field | JSON type | OpenAPI schema | Format |
|---|---|---|---|
| `id` | string | `string`, `format: uuid` | UUID v7, canonical lowercase `8-4-4-4-12` |
| `ownerName` | string | `string` | the trimmed name as stored |
| `ownerDocument` | string | `string` | the 11 digits as stored (not masked, spec Assumptions) |
| `balance` | number | `number`, `format: decimal` (never `string`) | exactly 4 fraction digits; `0.0000` for a new account (FR-014) |
| `createdAt` | string | `string`, `format: date-time` | UTC ISO-8601, exactly 3 fractional digits, `Z` suffix: `yyyy-MM-ddTHH:mm:ss.fffZ` (FR-021) |

All five fields are always present (`required` in the schema). No `status` and no `updatedAt`
field (FR-003, brief example).
