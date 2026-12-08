# Contract: Error responses (ProblemDetails, RFC 9457)

Introduced by this feature and reused by every later endpoint (FR-012, Principle V).

## Common shape

`Content-Type: application/problem+json`

| Member | Always | Value |
|---|---|---|
| `type` | yes | RFC 9110 section link for the status (ASP.NET Core defaults) |
| `title` | yes | fixed per code (table below) |
| `status` | yes | HTTP status |
| `code` | yes | stable domain code (table below) |
| `traceId` | yes | non-empty; `Activity.Current?.Id` (W3C `00-…`) or the request's trace identifier |
| `detail` | 404, 409, 415 only | fixed text; never contains submitted values, ids of other accounts, SQL, host names or exception text |
| `errors` | 400 only | object: field name → array of messages |

In the OpenAPI document, the problem schemas declare `code` and `traceId` as required string
properties (research R17).

## Codes produced by this feature

| Status | `code` | `title` | `detail` | Trigger |
|---|---|---|---|---|
| 400 | `VALIDATION_ERROR` | `One or more validation errors occurred.` | none | invalid fields (FR-006, FR-018); malformed body |
| 404 | `ACCOUNT_NOT_FOUND` | `Account not found.` | `No account exists with the given identifier.` | FR-011 |
| 409 | `ACCOUNT_ALREADY_EXISTS` | `Account already exists.` | `An account already exists for this owner document.` | FR-007, FR-008 |
| 415 | `UNSUPPORTED_MEDIA_TYPE` | `Unsupported media type.` | `The request body must be sent as application/json.` | FR-019: `BadHttpRequestException` with `StatusCode` 415 (body without `Content-Type`), or routing's empty 415 for a non-JSON `Content-Type` such as `text/plain`, rewritten by the 415-only status-code-pages writer (research R9) |
| 500 | `INTERNAL_ERROR` | `An unexpected error occurred.` | none | FR-013 |

## `errors` keys for 400

| Cause | Key | Messages |
|---|---|---|
| invalid owner name | `ownerName` | from data-model.md (OwnerName table) |
| invalid CPF | `ownerDocument` | from data-model.md (Cpf table) |
| a property with the wrong JSON type (e.g. `ownerDocument` as a number) | that property, camelCase | `The value has an invalid JSON type.` |
| body not valid JSON, not a JSON object, `null`, or empty | `body` | `The request body must be a JSON object.` |

- Both invalid fields are listed together in one response (US1 AS5).
- A wrong JSON type stops deserialization, so only that property is reported.

## Examples

```json
400 Bad Request
{ "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "code": "VALIDATION_ERROR",
  "errors": { "ownerName": ["Owner name is required."],
              "ownerDocument": ["Owner document must be a valid CPF of exactly 11 digits."] },
  "traceId": "00-…" }
```

```json
409 Conflict
{ "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Account already exists.",
  "status": 409,
  "code": "ACCOUNT_ALREADY_EXISTS",
  "detail": "An account already exists for this owner document.",
  "traceId": "00-…" }
```

```json
415 Unsupported Media Type
{ "type": "https://tools.ietf.org/html/rfc9110#section-15.5.16",
  "title": "Unsupported media type.",
  "status": 415,
  "code": "UNSUPPORTED_MEDIA_TYPE",
  "detail": "The request body must be sent as application/json.",
  "traceId": "00-…" }
```

```json
500 Internal Server Error
{ "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  "title": "An unexpected error occurred.",
  "status": 500,
  "code": "INTERNAL_ERROR",
  "traceId": "00-…" }
```

## Not covered

Responses the framework produces without an exception (unmatched route 404, 405) keep their empty
bodies, except 415, which always gets the `UNSUPPORTED_MEDIA_TYPE` problem above; Kestrel's 413, 408 and 431
keep their status with an empty body (research R9); the health probes keep their plain-text bodies (001 Complexity Tracking #2).
