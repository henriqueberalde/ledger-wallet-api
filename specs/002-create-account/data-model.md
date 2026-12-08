# Data Model: Create Account

## Domain (`src/Wallet.Domain`)

### Account (entity, aggregate root) — `Accounts/Account.cs`

| Field | Type | Rule | Source |
|---|---|---|---|
| `Id` | `Guid` | UUID v7 created by `Guid.CreateVersion7(CreatedAt)`; never supplied by a client | FR-002, brief Ids |
| `OwnerName` | `OwnerName` | see below | BR-06, FR-004 |
| `OwnerDocument` | `Cpf` | see below; unique across all accounts | BR-06, FR-005, FR-007 |
| `Balance` | `decimal` | `0.0000` on creation; never negative; this feature never changes it | BR-07, BR-03, FR-003 |
| `CreatedAt` | `DateTimeOffset` | UTC, truncated to whole milliseconds; equals the id's embedded timestamp | FR-002, research R11 |
| `UpdatedAt` | `DateTimeOffset` | equals `CreatedAt` on creation | Spec Assumptions |

- No status field (BR-07).
- Creation: `Account.Open(string? ownerName, string? ownerDocument, DateTimeOffset now)`. It validates
  both inputs, collects **every** failure and throws one `DomainValidationException` if any fails
  (US1 AS5). It never returns a partly valid account.
- `now` with a non-zero offset is converted to UTC before truncation.
- A private parameterless constructor exists for EF Core materialisation. Domain has no EF reference.

### OwnerName (value object) — `Accounts/OwnerName.cs`

- `MaxLength = 200` (named constant).
- Input is trimmed (`string.Trim()`). The trimmed value is what is validated and stored.
- Valid when: not null; after trimming, length in **Unicode code points** is 1–200
  (`EnumerateRunes().Count()`, matching PostgreSQL `varchar(200)`); the trimmed value contains no
  Unicode control character (category `Cc`) (FR-018). Trimming runs first, so a name made only of
  tabs or newlines is reported as "required", and a tab or newline *inside* a name as a control
  character.
- Non-ASCII letters are accepted and returned unchanged ("João Conceição").

| Case | Failure message (field `OwnerName`) |
|---|---|
| null, empty, or only white space | `Owner name is required.` |
| more than 200 code points after trimming | `Owner name must be at most 200 characters.` |
| contains a control character (FR-018) | `Owner name must not contain control characters.` |

### Cpf (value object) — `Accounts/Cpf.cs`

- `Length = 11` (named constant). `Value` is the 11 digits exactly as received.
- Valid when **all** hold:
  1. not null;
  2. exactly 11 characters;
  3. every character is an ASCII digit `'0'`–`'9'` (no punctuation, spaces, letters, or non-ASCII digits);
  4. not one digit repeated 11 times (`00000000000` … `99999999999`, rejected even though their check
     digits compute as valid);
  5. check digit 1: sum of the first 9 digits × weights 10…2; remainder r = sum mod 11; digit = 0 if
     r < 2, else 11 − r. Check digit 2: the same over the first 10 digits × weights 11…2.

| Case | Failure message (field `OwnerDocument`) |
|---|---|
| null or empty | `Owner document is required.` |
| any other invalid value | `Owner document must be a valid CPF of exactly 11 digits.` |

Messages never echo the submitted value.

### Supporting domain types

| Type | File | Shape |
|---|---|---|
| `ValidationFailure` | `Common/ValidationFailure.cs` | `sealed record (string Field, string Message)` |
| `DomainValidationException` | `Common/DomainValidationException.cs` | `IReadOnlyList<ValidationFailure> Failures`; at least one failure |
| `AccountAlreadyExistsException` | `Accounts/AccountAlreadyExistsException.cs` | no account data in message or properties (FR-017) |
| `AccountNotFoundException` | `Accounts/AccountNotFoundException.cs` | parameterless, fixed message, no account data (the unused `AccountId` was removed in the cleanup commit) |

## Application (`src/Wallet.Application`)

| Type | File | Shape |
|---|---|---|
| `CreateAccountCommand` | `Accounts/CreateAccountCommand.cs` | `sealed record (string? OwnerName, string? OwnerDocument)` |
| `AccountDetails` | `Accounts/AccountDetails.cs` | `sealed record (Guid Id, string OwnerName, string OwnerDocument, decimal Balance, DateTimeOffset CreatedAt)`; `static AccountDetails From(Account)` |
| `IAccountRepository` | `Accounts/IAccountRepository.cs` | `Task AddAsync(Account, CancellationToken)`; `Task<Account?> FindByIdAsync(Guid, CancellationToken)` (added by US3) |

Both handlers return `AccountDetails`, so create and read carry the same fields (FR-010, SC-001).
`UpdatedAt` is stored but not returned (brief example).

## HTTP contract types (`src/Wallet.Api/Accounts`, research R17)

| Type | File | Shape |
|---|---|---|
| `CreateAccountRequest` | `CreateAccountRequest.cs` | `sealed record` with `[Required] string? OwnerName`, `[Required] string? OwnerDocument`. Bound from the body and mapped to `CreateAccountCommand`. `[Required]` only documents the contract: no `AddValidation()`, so null values reach the domain, which reports them. |
| `AccountResponse` | `AccountResponse.cs` | `sealed record (Guid Id, string OwnerName, string OwnerDocument, decimal Balance, DateTimeOffset CreatedAt)`; `static AccountResponse From(AccountDetails)`. Every property carries `[Required]`, so the OpenAPI schema lists all five as required. The body of 201 and 200. |

## Configuration (`src/Wallet.Api/Documentation`, research R16)

| Options type | Key | Env var | Default (`appsettings.json`) | Development (`appsettings.Development.json`) | Rule |
|---|---|---|---|---|---|
| `ApiDocumentationOptions.Enabled` (`bool`) | `ApiDocumentation:Enabled` | `ApiDocumentation__Enabled` | `false` | `true` | Must parse as a boolean, or the host fails to start. When `false`, `/openapi/v1.json` and `/scalar` are not mapped. |

## Persistence (`src/Wallet.Infrastructure`, migration `CreateAccounts`)

Table `accounts` (brief "Data model", plus the BR-06 checks from research R5):

| Column | Type | Null | Default | Maps to |
|---|---|---|---|---|
| `id` | `uuid` | NOT NULL | none (never generated by the database) | `Account.Id` |
| `owner_name` | `varchar(200)` | NOT NULL | | `Account.OwnerName.Value` (value conversion; read back through `OwnerName.Parse`) |
| `owner_document` | `char(11)` | NOT NULL | | `Account.OwnerDocument.Value` (value conversion; read back through `Cpf.Parse`) |
| `balance` | `numeric(19,4)` | NOT NULL | `0` | `Account.Balance` |
| `created_at` | `timestamptz` | NOT NULL | | `Account.CreatedAt` |
| `updated_at` | `timestamptz` | NOT NULL | | `Account.UpdatedAt` |

| Constraint / index | Definition | Backs |
|---|---|---|
| `pk_accounts` | `PRIMARY KEY (id)` | |
| `ux_accounts_owner_document` | `UNIQUE INDEX (owner_document)` | BR-06, FR-008 |
| `ck_accounts_balance_non_negative` | `CHECK (balance >= 0)` | BR-03, Principle I |
| `ck_accounts_owner_document_digits` | `CHECK (owner_document ~ '^[0-9]{11}$')` | BR-06 |
| `ck_accounts_owner_name_not_blank` | `CHECK (btrim(owner_name) <> '')` | BR-06 |

- The unique-index name is a public constant on `AccountConfiguration`; the repository matches it
  (research R6).
- Never edit the migration after it is committed; later changes are new migrations.

## State transitions

None in this feature. An account is created once (balance 0.0000, `UpdatedAt = CreatedAt`) and only
read afterwards. Later features change `Balance` and `UpdatedAt` through ledger entries.

## Invariants checked by tests

| Invariant | Scope of the assertion (research R2) |
|---|---|
| No two accounts share a CPF | global: no `owner_document` with more than one row |
| `balance >= 0` | global |
| A new account's balance is 0.0000 | only the accounts the test created |
| A refused request writes nothing | rows matching the test's own fresh CPF or name marker |
