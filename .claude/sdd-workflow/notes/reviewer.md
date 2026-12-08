# reviewer: project notes (Ledger Wallet API)

Check these first:

1. **Money integrity**: no float/double for money; explicit AwayFromZero rounding; one
   transaction per operation; ledger entry written with every balance change; rows locked in
   ascending id order; idempotency key stored in the same transaction; rejected requests
   don't keep their key (BR-10).
2. **Concurrency**: could two parallel requests lose money, duplicate it or deadlock?
   Walk through the interleaving.
3. **Layering**: no framework or I/O in Domain; no business rules in endpoints,
   repositories or SQL.
4. **Tests**: every BR-xx touched has boundary tests; persistence tests use Testcontainers;
   concurrency tests exist for money operations; FakeTimeProvider for time.
5. **Contract**: routes, status codes, ProblemDetails `code`s and OpenAPI match
   `docs/product_brief.md`.
6. **Hygiene**: no `DateTime.UtcNow`, non-English identifiers, or edited committed migrations.
