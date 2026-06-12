# State (Shared Memory)

Current progress. The Product Owner updates this after each accepted unit of work.

## Status: Phase 2 (Domain) complete; next: architecture-test hardening, then Phase 3 (Application)

## Phases

| Phase | Description | Status |
|---|---|---|
| 0 | Foundations: solution, projects, global.json, shared memory, docker-compose + PostgreSQL | done |
| 1 | UI design (Claude Design) → capture in `design.md` | done |
| 2 | Domain: entities and invariants | done |
| 3 | Application: use cases, ports, validation | pending |
| 4 | Infrastructure: Npgsql repositories, BCrypt, JWT | pending |
| 5 | API: Auth and Tasks controllers, middleware, CORS | pending |
| 6 | Frontend: Angular auth flow, dashboard, task form | pending |
| 7 | Hardening, README, seed data, demo readiness | pending |

## Active task

Next unit (backend-engineer): harden the four architecture tests against the Windows App Control issue (open-questions.md #3) by replacing runtime `Assembly.Load` with metadata-only inspection (MetadataLoadContext), as a `test:` commit. Then Phase 3 (Application use cases + ports).

## Accepted commits

- Phase 0: `chore: scaffold solution, projects, and docker-compose` (7f4b5f9) — .NET 10 SDK 10.0.301 (global.json pins 10.0.300/latestPatch), 4 projects + 4 test projects (4 green architecture/smoke tests), postgres:17-alpine compose with verified seed (9 users / 50 tasks, BCrypt `$2b$12` hash of `Demo123!`). Both gates PASS.
- Phase 2: `feat: task and user domain entities with invariants` — `TaskItemStatus` enum (members match contract strings), `TaskItem`/`User` with Create/Rehydrate factories, explicit injected timestamps, `Update` matching the PUT shape; 25 new Domain tests (26/26 green). Both gates PASS; reviewer's two should-fixes (enum rename from `TaskStatus`, `nameof`) applied and fast-pass re-reviewed.

## Deferred review nits (fold into the next unit that touches the file)

- `docker-compose.yml`: parameterise `POSTGRES_DB` consistently (it is hard-coded while user/password use `${VAR:-default}`), incl. the healthcheck.
- `docker-compose.yml` healthcheck: `pg_isready` can report ready during the init-phase temporary server; when the API service gains `depends_on: service_healthy` (Phase 5/7), strengthen the check (e.g. `SELECT 1 FROM users LIMIT 1`) or add `start_period`.
- `TaskFlow.sln`: optional — regenerate with only `Any CPU` platforms to drop x64/x86 mapping noise.
- Test `.csproj` files: add trailing newlines at EOF.

## Notes

Update the table and the active task as work proceeds. Record the latest accepted commit per phase here.

## Quality review — Phase 2 Domain unit (code-quality-reviewer, 2026-06-12)

Verdict: PASS (no blockers). 26/26 tests green. Findings returned to backend-engineer to apply before commit:

- should-fix: rename `TaskFlow.Domain.TaskStatus` → `TaskItemStatus` (src/TaskFlow.Domain/TaskStatus.cs:7). Implicit usings auto-import `System.Threading.Tasks` into every file, so every consumer file needs a `using TaskStatus = TaskFlow.Domain.TaskStatus;` alias (both test files already do). Member names, not the type name, are the contract — rename is contract-safe and cheapest now, before Phase 3.
- should-fix: src/TaskFlow.Domain/TaskItem.cs:90 — hard-coded `"title"` param-name string in `ValidateTitle`; use `nameof(title)`.
- nit: src/TaskFlow.Domain/TaskItem.cs:77-79 — `validatedTitle` local is unnecessary; `Title = ValidateTitle(title);` still validates before any mutation.
