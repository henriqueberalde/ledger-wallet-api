# implementer: project notes (Ledger Wallet API)

## Architecture (Principle II)
- Api → Application → Domain. Infrastructure implements Application interfaces.
- `Wallet.Domain` has no EF Core, ASP.NET, Npgsql or HTTP references. The scan-cs hook checks this.
- Business rules live in the domain. Endpoints, repositories and SQL contain none.
- One public type per file; small classes; constructor injection of abstractions.

## Money (Principle I: non-negotiable)
- `decimal` only; round with `Math.Round(x, 4, MidpointRounding.AwayFromZero)`.
- Each operation runs in one transaction: balance change + ledger entry (+ idempotency record).
- Lock account rows with raw SQL `SELECT ... FOR UPDATE`, always in ascending id order.
- Mirror rules as DB constraints where possible (CHECK, UNIQUE, FK).
- Schema changes: `dotnet ef migrations add <Name>`. Never edit a committed migration.

## Other rules
- Time comes from the injected `TimeProvider`. Never use `DateTime.UtcNow`.
- Config goes in typed options with `ValidateOnStart`. No magic numbers.
- Errors are ProblemDetails with a stable `code` and `traceId`. Never leak internals.
- Ids are `Guid.CreateVersion7()`.
- Adding NuGet packages that plan.md doesn't list needs the user's approval.
- Build: `dotnet build`. Tests: `dotnet test`.
