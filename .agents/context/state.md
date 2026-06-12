# State (Shared Memory)

Current progress. The Product Owner updates this after each accepted unit of work.

## Status: Phase 4 (Infrastructure) in progress

## Phases

| Phase | Description | Status |
|---|---|---|
| 0 | Foundations: solution, projects, global.json, shared memory, docker-compose + PostgreSQL | done |
| 1 | UI design (Claude Design) → capture in `design.md` | done |
| 2 | Domain: entities and invariants | done |
| 3 | Application: use cases, ports, validation | done |
| 4 | Infrastructure: Npgsql repositories, BCrypt, JWT | in progress |
| 5 | API: Auth and Tasks controllers, middleware, CORS | pending |
| 6 | Frontend: Angular auth flow, dashboard, task form | pending |
| 7 | Hardening, README, seed data, demo readiness | pending |

## Active task

Phase 4 (backend-engineer), two sequential units:
- **4.1 Npgsql repositories** — TaskRepository + UserRepository with raw parameterised SQL implementing the ports; Testcontainers integration tests against real PostgreSQL using the db/init schema. Commit: `feat: npgsql repositories with integration tests`.
- **4.2 BCrypt + JWT** — BCrypt password hasher and JWT token service implementing IPasswordHasher/ITokenService; config-driven signing key. Commit: `feat: jwt token service and bcrypt password hashing`.

## Accepted commits

- Phase 0: `chore: scaffold solution, projects, and docker-compose` (7f4b5f9) — .NET 10 SDK 10.0.301 (global.json pins 10.0.300/latestPatch), 4 projects + 4 test projects (4 green architecture/smoke tests), postgres:17-alpine compose with verified seed (9 users / 50 tasks, BCrypt `$2b$12` hash of `Demo123!`). Both gates PASS.
- Phase 2: `feat: task and user domain entities with invariants` (36a3435) — `TaskItemStatus` enum (members match contract strings), `TaskItem`/`User` with Create/Rehydrate factories, explicit injected timestamps, `Update` matching the PUT shape; 25 new Domain tests (26/26 green). Both gates PASS; reviewer's two should-fixes (enum rename from `TaskStatus`, `nameof`) applied and fast-pass re-reviewed.
- Hardening: `test: inspect assembly metadata without runtime loading in architecture tests` (d8f708f) — architecture tests now read AssemblyRef rows via in-box System.Reflection.Metadata (PEReader over a file stream), immune to the Windows App Control block (open-questions.md #3, resolved). Both gates PASS.
- Phase 3.1: `feat: task CRUD use cases with validation` (9ec9fd6) — ITaskRepository port, TaskService, ValidationException/NotFoundException error model, TimeProvider clock; 17 tests. Both gates PASS.
- Phase 4.1: `feat: npgsql repositories with integration tests` — TaskRepository/UserRepository (Npgsql 10.0.3, NpgsqlDataSource, named-parameter SQL, UPDATE/DELETE user-scoped, 23505 → ConflictException), 17 Testcontainers integration tests incl. forged-userId defense-in-depth proof (87/87 suite-wide). Both gates PASS; reviewer ruled SQLSTATE-only filtering correct over ConstraintName pinning.
- Phase 3.2: `feat: auth use cases (register, login)` — IUserRepository/IPasswordHasher/ITokenService ports, AuthService (register with min-8 password + 409 conflict; login with generic 401 via single throw site + burn-a-Hash timing equalisation; current-user lookup), ConflictException/UnauthorizedException added to the error model; 24 tests (70/70 suite-wide). Both gates PASS; PO acked the two contract additions (IUserRepository.GetByIdAsync, password policy).

## Notes for later phases

- Phase 4 (Infrastructure): `ITaskRepository.UpdateAsync` is not userId-scoped by signature (service fetches scoped first) — the SQL UPDATE must still include `user_id` in the WHERE clause as defense-in-depth (quality-review note from 3.1).
- Phase 4 (Infrastructure): registration has a check-then-insert race — the Npgsql IUserRepository should map the `users.username` unique-violation (SQLSTATE 23505) to `ConflictException` (note from 3.2).
- Deferred nits from 3.1/3.2 (fold into the next unit touching the file): `TaskService.cs` status error message hardcodes the enum names — use `string.Join(", ", Enum.GetNames<TaskItemStatus>())`; `ValidationException` stores callers' mutable dictionaries (two call sites now, both method-local and safe — take a defensive copy if a third appears); `AuthService.cs:78` `int? minPasswordLength` policy switch could be two named wrapper methods.

- The Application/Infrastructure forbidden-reference architecture tests are vacuously green until those layers actually consume dependencies (the compiler emits AssemblyRef rows only for used assemblies). They gain teeth from Phase 3/4 onward — same behaviour as the old Assembly.Load version, just worth knowing.
- Domain.Tests' allow-list uses `StartsWith("System")`; if ever revisited, tighten to `System.` + exact `System`/`netstandard`.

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

## Quality review — Phase 3.2 Auth use cases (code-quality-reviewer, 2026-06-12)

Verdict: PASS (no blockers). 42/42 Application tests green (24 new). Findings returned to backend-engineer:

- should-fix: `.agents/context/contracts.md:17` — the password-policy blockquote is inserted between rows of the Auth API table, splitting it; the login and `/me` rows lose their header and render broken. Move the note below the table and reference it from the register row.
- should-fix: conventions.md DTO-boundary bullet says inputs are command records, but `AuthService.RegisterAsync`/`LoginAsync` take raw strings. Either add a small `Credentials(Username, Password)` record or amend the bullet to document the pre-auth exception (as the service-shape bullet did for `userId`).
- nit: `AuthService.cs:78` — `int? minPasswordLength` as a policy switch; acceptable with the named argument + comment, two named wrappers would read better.
- nit: stale premise in the 3.1 deferred note — `ValidationException` "single call site" is no longer true (AuthService adds a second). Still safe (dictionaries are method-local), update the note.

Security-sensitive paths verified as code quality: single throw site (`InvalidCredentials()`) structurally guarantees 401 indistinguishability and is pinned by a type+message identity test; burn-a-Hash branch is commented with its why and pinned by `Received(1).Hash(...)`; zero-port-call validation tests cover all three ports; ct flow pinned via a real CTS token.
