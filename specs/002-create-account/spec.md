# Feature Specification: Create Account

**Feature Branch**: `002-create-account`

**Created**: 2026-12-08

**Status**: Draft

**Input**: User description: "Create account: POST /api/v1/accounts with owner name and CPF (BR-06, BR-07), and GET /api/v1/accounts/{id}, as in the product brief (docs/product_brief.md: API examples, errors table incl. 409 ACCOUNT_ALREADY_EXISTS, data model for the accounts table, invariant \"no two accounts share a CPF\", and the testing checklist items for BR-06 and the concurrency case \"10 parallel creates with the same CPF produce one account and nine 409s\")."

## User Scenarios & Testing *(mandatory)*

The users of this feature are API clients (an app or back office acting for a person) that open
wallet accounts and look them up. There is no authentication (brief: Out of scope), so any
client may create or read any account.

### User Story 1 - Open an account for a person (Priority: P1)

A client sends the owner's name and CPF and gets back a new account with its own identifier,
a zero balance and its creation time. The response tells the client where the account can be
read afterwards.

**Why this priority**: Every other wallet feature (deposit, withdraw, transfer, balance, history)
needs an account to exist. Without this story nothing else can be built or demonstrated.

**Independent Test**: Create an account with a valid name and CPF; the response contains a new
identifier, the name and CPF as stored, a balance of exactly 0.0000 and a creation time, and
points to where the account can be read.

**Acceptance Scenarios**:

1. **Given** no account exists for CPF 52998224725, **When** a client creates an account for "Maria Silva" with that CPF, **Then** the account is created, the response is "created" with the account's location, and the body shows a new identifier, "Maria Silva", "52998224725", a balance of 0.0000 and a creation time in UTC.
2. **Given** two accounts are created one after the other, **When** their identifiers are compared, **Then** they are different and the later one sorts after the earlier one.
3. **Given** a request whose owner name is empty, longer than 200 characters, or missing, **When** the client submits it, **Then** it is rejected as a validation error naming the owner name field, and no account is created.
4. **Given** a request whose CPF is missing, has the wrong number of digits, contains letters, has wrong check digits, or repeats one digit eleven times (e.g. 11111111111), **When** the client submits it, **Then** it is rejected as a validation error naming the CPF field, and no account is created.
5. **Given** a request with both an invalid name and an invalid CPF, **When** the client submits it, **Then** a single validation error response lists both fields.
6. **Given** a body that is not valid JSON or is not an object, **When** the client submits it, **Then** it is rejected as a validation error and no account is created.

---

### User Story 2 - One account per CPF (Priority: P1)

A person may hold only one account (BR-06). A second request for a CPF that already has an
account is refused with a conflict, and the existing account is unchanged. This holds even when
many requests for the same CPF arrive at the same moment.

**Why this priority**: The rule is a business invariant from the brief ("No two accounts share a
CPF"). Breaking it under concurrent requests would corrupt the data every later feature relies on.

**Independent Test**: Create an account for a CPF, then try again with the same CPF and a
different name; the second request is refused as a conflict and only the first account exists.
Then send 10 simultaneous creates for a fresh CPF; exactly one succeeds and nine are refused.

**Acceptance Scenarios**:

1. **Given** an account exists for CPF 52998224725, **When** a client creates another account with that CPF (any name), **Then** the request is refused with the "account already exists" conflict and no second account is created.
2. **Given** no account exists for a CPF, **When** 10 clients create an account for that CPF at the same time, **Then** exactly one account exists afterwards, one request succeeds and the other nine are refused with the "account already exists" conflict; none fails with an unexpected error.
3. **Given** a request is refused as a duplicate, **When** the response is inspected, **Then** it does not reveal the existing account's identifier or owner name.

---

### User Story 3 - Read an account (Priority: P2)

A client reads an account by its identifier and gets the same details that were returned when
it was created: identifier, owner name, CPF, balance and creation time.

**Why this priority**: Clients need to confirm an account and show its owner. It depends on
Story 1 and is the read side of it, so it comes second.

**Independent Test**: Create an account, then read it by the returned identifier (and by
following the returned location); the details match the creation response.

**Acceptance Scenarios**:

1. **Given** an account was created, **When** a client reads it by its identifier, **Then** the response is "OK" with the same identifier, owner name, CPF, balance (0.0000) and creation time as the creation response.
2. **Given** no account has a given identifier, **When** a client reads it, **Then** the response is "not found" with the "account not found" code.
3. **Given** an identifier that is not a valid identifier format (e.g. "abc"), **When** a client reads it, **Then** the response is "not found" with the "account not found" code.

---

### Edge Cases

- **Edge-Case-NameBoundaries**: a name of exactly 1 and exactly 200 characters is accepted; 0 and 201 are rejected. Leading and trailing spaces are removed before the length check, so a name made only of spaces is rejected.
- **Edge-Case-NameNonAscii**: names with accents and other non-ASCII letters (e.g. "João Conceição") are accepted and returned unchanged; length counts characters, not bytes.
- **Edge-Case-CpfRepeatedDigits**: all eleven repeated-digit CPFs (00000000000 … 99999999999) are rejected even where their check digits would compute as valid.
- **Edge-Case-CpfFormatting**: a CPF written with punctuation or spaces (e.g. "529.982.247-25" or " 52998224725") is rejected as a validation error; clients send exactly 11 digits and nothing else.
- **Edge-Case-CpfNotString**: a CPF sent as a JSON number instead of text is rejected as a validation error (a number would lose leading zeros).
- **Edge-Case-ConcurrentDuplicate**: simultaneous creates for the same CPF never produce two accounts or an internal error; the losers get the "account already exists" conflict.
- **Edge-Case-NameControlCharacters**: an owner name containing control characters (tab, newline, U+0000 and the rest of the Unicode control category) is rejected as a validation error naming the owner name field.
- **Edge-Case-NonJsonContentType**: a create request whose body is not declared as JSON (e.g. `text/plain`, or no content type) is refused with 415 UNSUPPORTED_MEDIA_TYPE, and no account is created.
- **Edge-Case-UnknownFields**: extra fields in the request (e.g. "balance": 100) are ignored; a client cannot set the balance, identifier or creation time.
- **Edge-Case-DatabaseUnavailable**: if storage is unreachable, the request fails with the generic internal error and no internal details; nothing is partially created.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The system MUST let a client create an account by supplying an owner name and an owner CPF.
- **FR-002**: The system MUST assign each new account a unique identifier that sorts by creation time (brief: UUID v7), and record its creation time in UTC from the system clock.
- **FR-003**: A new account MUST start with a balance of exactly 0.0000 (BR-07). Accounts have no status: they cannot be blocked or closed, and no status appears in any response.
- **FR-004**: The system MUST accept an owner name of 1 to 200 characters after removing leading and trailing whitespace, and store the trimmed name (BR-06).
- **FR-005**: The system MUST accept only a valid CPF: a string of exactly 11 digits with no other characters (no punctuation, spaces or formatting), both check digits correct, and not one digit repeated eleven times; it is stored exactly as received (BR-06).
- **FR-006**: The system MUST reject an invalid create request with a validation error (status 400, code VALIDATION_ERROR) that lists every invalid field, and MUST NOT create anything.
- **FR-007**: The system MUST refuse to create a second account for a CPF that already has one, with a conflict (status 409, code ACCOUNT_ALREADY_EXISTS), creating nothing and leaving the existing account unchanged (BR-06).
- **FR-008**: The one-account-per-CPF rule MUST hold under concurrent requests: the storage layer itself MUST guarantee uniqueness, and a request that loses the race MUST receive the same 409 conflict, never an internal error.
- **FR-009**: A successful create MUST respond 201 Created with a location pointing to the new account, and a body containing the identifier, owner name, CPF, balance and creation time.
- **FR-010**: The system MUST let a client read an account by identifier, responding 200 OK with the same fields as the create response.
- **FR-011**: Reading an identifier that does not exist, or is not a valid identifier, MUST respond 404 with code ACCOUNT_NOT_FOUND.
- **FR-012**: Every error response MUST be a problem-details document (`application/problem+json`) with a `code` and a `traceId`; validation errors MUST also carry per-field `errors` (brief: Errors).
- **FR-013**: Unexpected failures MUST respond 500 with code INTERNAL_ERROR and expose no internal details (stack traces, SQL, connection strings).
- **FR-014**: Monetary values in responses MUST be exact decimals with 4 decimal places (a new account shows 0.0000), never floating point.
- **FR-015**: Both endpoints MUST live under `/api/v1` (brief: API): `POST /api/v1/accounts` and `GET /api/v1/accounts/{id}`.
- **FR-016**: The system MUST NOT write a full CPF to logs; log entries for account creation identify the account by its identifier.
- **FR-017**: A duplicate-CPF conflict response MUST NOT reveal the existing account's identifier or owner name.
- **FR-018**: An owner name containing control characters MUST be rejected as a validation error (400 VALIDATION_ERROR on the owner name field).
- **FR-019**: A create request whose body is not declared as JSON MUST be refused with 415 and code UNSUPPORTED_MEDIA_TYPE, as a problem-details document, creating nothing.
- **FR-020**: The service MUST publish a machine-readable OpenAPI description of its API covering the account endpoints (request and response shapes, and the error responses with their status codes) and the health endpoints, and MUST offer an interactive API reference (Scalar UI) for developers.
- **FR-021**: Timestamps in account responses MUST be UTC ISO-8601 with exactly three fractional-second digits and a `Z` suffix (e.g. `2026-12-07T15:00:00.000Z`), so the create and read responses carry identical values.

### Key Entities

- **Account**: a single-currency wallet owned by one person. Attributes: identifier (time-sortable, unique), owner name (1–200 characters), owner CPF (11 digits, unique across all accounts), balance (exact decimal with 4 places, never negative, starts at 0.0000), created time and last-updated time (UTC). No status. Later features change its balance through ledger entries; this feature only creates and reads it.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A client can open an account and read it back in two requests, and the read returns exactly what the create returned.
- **SC-002**: In 10 simultaneous creates for the same CPF, exactly 1 succeeds and 9 are refused as duplicates, in every run; zero requests end in an internal error.
- **SC-003**: 100% of the brief's BR-06 domain checks pass: valid CPFs accepted; wrong check digits, wrong length and all repeated-digit CPFs rejected.
- **SC-004**: Every error this feature can produce (400 VALIDATION_ERROR, 404 ACCOUNT_NOT_FOUND, 409 ACCOUNT_ALREADY_EXISTS, 415 UNSUPPORTED_MEDIA_TYPE) is returned for its case with the documented shape, and in each case the number of stored accounts is unchanged.
- **SC-005**: After any test sequence, no two stored accounts share a CPF and every account's balance is 0.0000.

## Clarifications

### Session 2026-12-08

- Q: How is a formatted CPF (e.g. "529.982.247-25") handled? → A: Rejected as a validation error; only exactly 11 digits are accepted.
- Q: Owner names with control characters? → A: Rejected as 400 VALIDATION_ERROR.
- Q: POST with a non-JSON content type? → A: 415 UNSUPPORTED_MEDIA_TYPE (new code, added to the brief's error table).
- Q: OpenAPI document and Scalar UI now or later? → A: Now, in this feature.
- Q: Timestamp format? → A: Fixed milliseconds, e.g. 2026-12-07T15:00:00.000Z.

## Assumptions

- No authentication or authorization (brief: Out of scope); any client can create and read any account.
- The response field names and shapes follow the brief's example: `ownerName`, `ownerDocument`, `balance`, `id`, `createdAt`.
- Name length counts characters as stored, after trimming; no other normalisation (case, inner spaces) is applied.
- The CPF is returned in full in create and read responses, as in the brief's example; it is not masked.
- The account table follows the brief's data model, including `updated_at` (equal to `created_at` on creation) and the unique CPF index; this feature introduces the first database schema change.
- The balance read endpoint (`/accounts/{id}/balance`), currency display and history are later features, not part of this one.
- A non-GUID path identifier is treated as "not found" rather than a malformed request, so clients see one outcome for any id that names no account.
