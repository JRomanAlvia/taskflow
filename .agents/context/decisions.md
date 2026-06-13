# Decisions (Shared Memory)

Confirmed architecture and design decisions. Mirrors the ADRs in `docs/architecture-and-decisions.md`. Agents treat this as authoritative.

## User story

As a registered user, I want to manage a personal list of tasks (title, description, status, due date) so that I can track my work and its progress. Registration and login are required; a user can only see and modify their own tasks; unauthenticated requests to task endpoints are rejected.

## Confirmed decisions

- **Architecture:** Clean Architecture in four projects — Domain, Application, Infrastructure, Web (API). Dependencies point inward only. The Application layer defines interfaces; Infrastructure implements them.
- **Runtime:** .NET 10 (LTS), pinned via `global.json`. Fallback: .NET 8 if the build environment requires it.
- **API:** Single ASP.NET Core Web API host with two controller groups — Auth and Tasks.
- **Data store:** PostgreSQL, accessed with the raw Npgsql driver and hand-written, parameterised SQL.
- **No ORM / no Mediator:** Entity Framework, Dapper, and Mediator libraries are prohibited. Use plain injectable application services.
- **Auth:** JWT bearer tokens; BCrypt password hashing. No ASP.NET Core Identity EF stores.
- **Testing:** TDD with xUnit, NSubstitute, FluentAssertions; repository integration tests via Testcontainers against real PostgreSQL.
- **Frontend:** Angular 21 (standalone components, signals).
- **FluentAssertions pinned to 7.x (7.2.2):** v8+ moved to a commercial (Xceed) licence; 7.x is the last Apache-2.0 line. Do not upgrade to 8 without a licensing decision.
- **HTTPS enforcement opt-out (Phase 7.1):** HSTS + HTTPS redirection are enforced by default on every non-Development host; the ONLY way to disable them is the explicit config flag `TlsTerminatedUpstream=true`, which the compose `api` service sets because TLS is terminated upstream and the container serves plain HTTP on :8080. Fail-safe by design — never infer enforcement from URL strings (an earlier URL-sniffing form failed open for self-TLS deploys configured via `Kestrel:Endpoints`).
- **Packaging:** docker-compose for API, PostgreSQL, and frontend, with seeded data.
- **Security baseline:** JWT, BCrypt, parameterised SQL, per-user ownership scoping, input validation, secrets via configuration, named CORS policy for the Angular origin, generic auth errors, HTTPS/HSTS. Deferred (future work): API rate limiting on auth endpoints, account lockout/MFA, refresh-token rotation, security-headers middleware.

## Seeded demo data

- **9 users**, seeded via the database init script. Usernames `user1` … `user9`, sharing a known demo password (e.g. `Demo123!`) stored only as a BCrypt hash. `user1` is the primary demo account used in the presentation.
- **50 tasks total**, distributed across the users — the primary demo account (`user1`) holds a richer set (~10–12) for the walkthrough, the rest are spread across the others.
- Tasks span a mix of statuses (`Pending`, `InProgress`, `Done`) and due dates (past, today, and future) so status colour-coding and any sorting are visible in the demo.
- Demo credentials are documented in the README.

## Open / to confirm

- ~~Final palette, typography, and component set to capture from the Claude Design output into `design.md`.~~ Resolved: captured in `design.md` (colours, typography, shape/spacing, core components).
