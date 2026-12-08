# Contract: Health Endpoints

Infrastructure probes. They sit at the root, outside `/api/v1`, and are not versioned wallet
resources (spec Assumptions; plan Complexity Tracking #2). They need no authentication and no
`Idempotency-Key`.

## GET /health/live

| Condition | Status | Content-Type | Body |
|---|---|---|---|
| Process can serve requests (regardless of database) | 200 OK | `text/plain` | `Healthy` |

Runs no health checks (FR-001, SC-002).

## GET /health/ready

| Condition | Status | Content-Type | Body |
|---|---|---|---|
| Database reachable (`database` check succeeds) | 200 OK | `text/plain` | `Healthy` |
| Database unreachable, or check fails for any reason | 503 Service Unavailable | `text/plain` | `Unhealthy` |

Runs every registered check (currently only `database`) on each request (FR-002, SC-003).

## Rules common to both

- The body is exactly the status word. It never contains connection strings, host names,
  exception messages, exception type names or stack traces (FR-003).
- Clients read only the status code. The body is informational.
- Other methods on these paths are not part of the contract.
- Any other path under `/health/` (e.g. `/health/other`) is not a probe and answers 404 Not Found
  (spec Edge Cases).

## Startup contract (FR-004)

If `ConnectionStrings:Wallet` is missing, empty or whitespace, the host does not start: startup
throws `OptionsValidationException` naming the key. No endpoint is served.
