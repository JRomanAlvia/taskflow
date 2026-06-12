# State (Shared Memory)

Current progress. The Product Owner updates this after each accepted unit of work.

## Status: Phase 0 complete; next up Phase 2 (Domain)

## Phases

| Phase | Description | Status |
|---|---|---|
| 0 | Foundations: solution, projects, global.json, shared memory, docker-compose + PostgreSQL | done |
| 1 | UI design (Claude Design) → capture in `design.md` | done |
| 2 | Domain: entities and invariants | pending |
| 3 | Application: use cases, ports, validation | pending |
| 4 | Infrastructure: Npgsql repositories, BCrypt, JWT | pending |
| 5 | API: Auth and Tasks controllers, middleware, CORS | pending |
| 6 | Frontend: Angular auth flow, dashboard, task form | pending |
| 7 | Hardening, README, seed data, demo readiness | pending |

## Active task

None — Phase 0 accepted. Next: Phase 2 (Domain entities and invariants), to be decomposed and assigned.

## Accepted commits

- Phase 0: `chore: scaffold solution, projects, and docker-compose` — .NET 10 SDK 10.0.301 (global.json pins 10.0.300/latestPatch), 4 projects + 4 test projects (4 green architecture/smoke tests), postgres:17-alpine compose with verified seed (9 users / 50 tasks, BCrypt `$2b$12` hash of `Demo123!`). Both gates PASS.

## Deferred review nits (fold into the next unit that touches the file)

- `docker-compose.yml`: parameterise `POSTGRES_DB` consistently (it is hard-coded while user/password use `${VAR:-default}`), incl. the healthcheck.
- `docker-compose.yml` healthcheck: `pg_isready` can report ready during the init-phase temporary server; when the API service gains `depends_on: service_healthy` (Phase 5/7), strengthen the check (e.g. `SELECT 1 FROM users LIMIT 1`) or add `start_period`.
- `TaskFlow.sln`: optional — regenerate with only `Any CPU` platforms to drop x64/x86 mapping noise.
- Test `.csproj` files: add trailing newlines at EOF.

## Notes

Update the table and the active task as work proceeds. Record the latest accepted commit per phase here.
