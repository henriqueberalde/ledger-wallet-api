# Feature Specification: Walking Skeleton

**Feature Branch**: `001-walking-skeleton`

**Created**: 2026-12-08

**Status**: Draft

**Input**: User description: "Walking skeleton: Wallet.sln with the four src projects and two test projects from the product brief layout, a Testcontainers PostgreSQL test fixture, and a GET /health endpoint covered by an integration test"

## User Scenarios & Testing *(mandatory)*

The "users" of this feature are the operators and the platform that run the service (the load
balancer, the container orchestrator) and the developers who build every later feature on top
of it. No wallet behaviour is delivered yet.

### User Story 1 - Operators can tell whether the service is alive (Priority: P1)

An operator or the container orchestrator asks the running service whether its process is up
and able to answer requests. The answer must not depend on the database, so a database outage
does not get healthy processes restarted.

**Why this priority**: It is the smallest end-to-end slice: a request reaches the running
service and gets a response. Everything else builds on a service that starts and answers.

**Independent Test**: Start the service and request the liveness check; it answers success.

**Acceptance Scenarios**:

1. **Given** the service is running, **When** the liveness check is requested, **Then** it answers success.
2. **Given** the service is running but the database is unreachable, **When** the liveness check is requested, **Then** it still answers success.

---

### User Story 2 - The load balancer only sends traffic to instances that can serve it (Priority: P1)

The load balancer asks each instance whether it is ready to serve traffic. An instance is ready
only when it can reach its database; otherwise the load balancer takes it out of rotation.

**Why this priority**: The deployment (brief: AWS section) routes traffic based on this check,
and every wallet operation needs the database.

**Independent Test**: Start the service against a real database and request the readiness
check; it answers success. Make the database unreachable; it answers not ready.

**Acceptance Scenarios**:

1. **Given** the service is running and its database is reachable, **When** the readiness check is requested, **Then** it answers success.
2. **Given** the service is running and its database is unreachable, **When** the readiness check is requested, **Then** it answers "service unavailable", without exposing internal details such as connection strings, hostnames or exception messages.

---

### User Story 3 - Developers have a ready-made structure and test harness (Priority: P2)

A developer starting the next feature finds the solution already split into the layers the
brief prescribes, with dependencies pointing inward, plus a domain test project and an
integration test project whose tests run the real service against a real, disposable
PostgreSQL database.

**Why this priority**: Every later feature depends on it, but it delivers no operator-visible
behaviour on its own, and stories 1–2 already exercise most of it.

**Independent Test**: From a clean checkout with a container runtime available, one build
command and one test command succeed, and the integration tests run against a database the
test run started and disposed of by itself.

**Acceptance Scenarios**:

1. **Given** a clean checkout, **When** the solution is built, **Then** it builds without errors or warnings treated as errors.
2. **Given** a container runtime is available, **When** the full test suite runs, **Then** the integration tests start their own PostgreSQL database, run against it, and remove it afterwards.
3. **Given** the solution, **When** its project references are inspected, **Then** they follow Api → Application → Domain, Infrastructure → Application, and Domain references no framework or I/O library.

---

### Edge Cases

- The database is unreachable when the service starts: the service still starts and answers liveness; readiness answers "service unavailable" until the database is reachable.
- The database connection setting is missing or empty: the service refuses to start (Principle VI) instead of starting and failing later.
- An unknown path under the health routes (e.g. `/health/other`) is not a health check: it answers "not found".
- Health checks are not wallet resources: they live outside the `/api/v1` prefix and do not require an idempotency key.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The service MUST expose a liveness check at `GET /health/live` that answers 200 OK whenever the process can serve requests, independent of the database.
- **FR-002**: The service MUST expose a readiness check at `GET /health/ready` that answers 200 OK when the database is reachable and 503 Service Unavailable when it is not.
- **FR-003**: Health check responses MUST NOT expose internal details (connection strings, hostnames, exception messages, stack traces).
- **FR-004**: The service MUST refuse to start when the database connection setting is missing or empty.
- **FR-005**: The solution MUST contain the four application layers named in the brief (Domain, Application, Infrastructure, Api) with dependencies pointing inward, and Domain MUST NOT depend on any framework or I/O library.
- **FR-006**: The solution MUST contain a domain test project and an API integration test project, laid out as in the brief.
- **FR-007**: Integration tests MUST run the real service against a real PostgreSQL database that the test run starts and disposes of itself; no in-memory or mocked database.
- **FR-008**: The database connection setting MUST come from configuration overridable by environment variables, and no secret MUST be committed.

### Key Entities

None. This feature stores no business data.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: From a clean checkout with a container runtime available, one build command and one test command complete successfully with zero failing tests.
- **SC-002**: The liveness check answers success in 100% of requests while the database is down.
- **SC-003**: The readiness check reflects database availability: success while reachable, "service unavailable" while not, in 100% of test runs.
- **SC-004**: The full test suite, including starting and disposing of the test database, finishes in under 2 minutes on a typical developer machine or CI runner.
- **SC-005**: The next feature (create account) can be planned without adding any new project or test project to the solution.

## Assumptions

- **Health routes follow the brief, not the one-line description.** The brief's endpoint table defines `GET /health/live` and `GET /health/ready`, and its AWS section and delivery checklist have the load balancer check `/health/ready`. "GET /health" in the input was shorthand for these two checks, so there is no plain `/health` route.
- **Health routes sit at the root, outside `/api/v1`.** The brief's AWS section and delivery checklist both reference `/health/ready` without the prefix; health checks are infrastructure probes, not versioned wallet resources.
- **Health responses use the platform's standard plain health status body** (e.g. "Healthy"/"Unhealthy"); the brief defines no body, and probes only read the status code.
- **Database outage at startup does not stop the service.** Only missing configuration stops it (Principle VI); an unreachable database is reported through readiness, which is what the load balancer needs.
- **Out of scope here:** wallet endpoints, the database schema and migrations, OpenAPI/Scalar, ProblemDetails error handling for wallet endpoints, Docker Compose, the load test folder contents, Terraform and deployment. Each belongs to a later feature.
