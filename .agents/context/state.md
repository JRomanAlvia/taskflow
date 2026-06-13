# State (Shared Memory)

Current progress. The Product Owner updates this after each accepted unit of work.

## Status: COMPLETE & HANDOFF-READY — all phases done + final review and polish; full stack builds/tests/runs via one `docker compose up`

## Phases

| Phase | Description | Status |
|---|---|---|
| 0 | Foundations: solution, projects, global.json, shared memory, docker-compose + PostgreSQL | done |
| 1 | UI design (Claude Design) → capture in `design.md` | done |
| 2 | Domain: entities and invariants | done |
| 3 | Application: use cases, ports, validation | done |
| 4 | Infrastructure: Npgsql repositories, BCrypt, JWT | done |
| 5 | API: Auth and Tasks controllers, middleware, CORS | done |
| 6 | Frontend: Angular auth flow, dashboard, task form | done |
| 7 | Hardening, README, seed data, demo readiness | done |

## Active task

None — build complete, plus a final external-reviewer-readiness pass. The full stack builds (`-warnaserror`, 0 warnings), all tests pass (135 backend + 82 frontend = 217), one `docker compose up --build` serves the app at http://localhost:4200 with seeded demo data (user1/Demo123!), and CI runs build + both suites on push/PR.

## Post-handoff enhancement — interactive API explorer (gated, both gates PASS)
- Added an OpenAPI + Scalar API explorer so the backend can be demonstrated standalone (no Angular UI): built-in `Microsoft.AspNetCore.OpenApi` 10.0.9 + `Scalar.AspNetCore` 2.16.3 (both verified net10.0-listed). Spec at `/openapi/v1.json`, UI at `/scalar` (self-hosted bundle, fonts CDN disabled → renders offline). JWT Bearer security scheme via a document transformer; public register/login marked open via an operation transformer driven off auth metadata (so the doc matches runtime). `[ProducesResponseType]`/`[Tags]`/XML summaries on the controllers (GenerateDocumentationFile enabled, CS1591 suppressed). Enabled in the Production container for the demo (documented caveat that prod would gate it). Reachable at `http://localhost:5287/scalar`; login→Authorize→CRUD flow verified live. 138 backend tests (was 136). Reviewer-flagged doc-accuracy fixes (inert summaries; public-endpoint false lock) applied and re-gated.

## Final review & handoff polish (post-Phase-7, all gated, both gates PASS)
- Three independent final reviews (holistic code-quality, clean-slate build/test/repro verification, and a security audit): all green — "strong senior-level submission," zero Critical/High security issues, reproducible one-command demo. Findings were nits/lows only.
- Handoff decisions (human): **keep the full AI-orchestration showcase** (agent definitions, shared memory, CLAUDE.md, docs all ship) and **keep the honest gated commit history**. Only `SETUP-AGENTS.md` (stale one-time setup) removed.
- Applied: `docs/architecture-and-decisions.md` API project name corrected (`TaskFlow.Api`→`TaskFlow.Web`); CI workflow (`.github/workflows/ci.yml`, badge `JRomanAlvia/taskflow`); SPA security response headers in `frontend/nginx.conf` (4 enforcing + CSP Report-Only); `TaskService` status message derived from `Enum.GetNames<TaskItemStatus>()`; README npm-audit note; residual security tradeoffs recorded in `decisions.md`.

## Known non-blocking items (post-delivery backlog, none demo-affecting)
- `npm audit`: 4 high-severity advisories, all esbuild-transitive **dev-tooling only** (no fix available); shipped static-asset runtime unaffected. Noted in README.
- API container logs benign warnings: DataProtection key-persistence (x2), HTTP_PORTS/URLS override, and an intermittent `libgssapi_krb5.so.2` native probe (Npgsql Kerberos probe; falls back to password auth — login/queries succeed). Cosmetic.
- CSP is Report-Only — promote to enforcing after a real-browser zero-violation check.
- Remaining deferred nits (fold into the next unit touching the file): `TaskFlow.sln` Any-CPU platform-mapping noise; auth-page array-order test assertion; `routeConfig.path` mode coupling. (The `TaskService` hardcoded-enum-names nit is now FIXED.)
- Final pass: clean one-command end-to-end demo, no console warnings.

## Accepted commits

- Phase 0: `chore: scaffold solution, projects, and docker-compose` (7f4b5f9) — .NET 10 SDK 10.0.301 (global.json pins 10.0.300/latestPatch), 4 projects + 4 test projects (4 green architecture/smoke tests), postgres:17-alpine compose with verified seed (9 users / 50 tasks, BCrypt `$2b$12` hash of `Demo123!`). Both gates PASS.
- Phase 2: `feat: task and user domain entities with invariants` (36a3435) — `TaskItemStatus` enum (members match contract strings), `TaskItem`/`User` with Create/Rehydrate factories, explicit injected timestamps, `Update` matching the PUT shape; 25 new Domain tests (26/26 green). Both gates PASS; reviewer's two should-fixes (enum rename from `TaskStatus`, `nameof`) applied and fast-pass re-reviewed.
- Hardening: `test: inspect assembly metadata without runtime loading in architecture tests` (d8f708f) — architecture tests now read AssemblyRef rows via in-box System.Reflection.Metadata (PEReader over a file stream), immune to the Windows App Control block (open-questions.md #3, resolved). Both gates PASS.
- Phase 3.1: `feat: task CRUD use cases with validation` (9ec9fd6) — ITaskRepository port, TaskService, ValidationException/NotFoundException error model, TimeProvider clock; 17 tests. Both gates PASS.
- Phase 7.1: `chore: containerise api and frontend for one-command compose` — Dockerfile.api (multi-stage sdk:10.0→aspnet:10.0, non-root, HTTP-only), frontend/Dockerfile (node:22→nginx:alpine serving the SPA + reverse-proxying /api→api:8080, same-origin so no container-path CORS), compose `api`+`frontend` wired to `db` (env-injected demo Jwt key, `depends_on: service_healthy`, seed-aware healthcheck, parameterised POSTGRES_DB). One `docker compose up` serves the app at http://localhost:4200; verified live (login user1, 12 tasks, 401, 201 InProgress write) with 9/50 fresh seed and clean teardown. Quality gate caught a fail-open HTTPS guard (URL-sniffing) → replaced with explicit `TlsTerminatedUpstream` opt-out (fails safe); both nits (non-root, dead test-csproj copies) fixed. 135 .NET tests green. Both gates PASS.
- Phase 6.2: `feat: angular tasks dashboard and task form` — TasksApi (typed), TasksStore (signals, in-place sync from server-returned entity, error leaves list intact), compact dashboard with status colour-coding + filter chips + inline status change, modal task-form (create/edit, client + mapped-server 400 validation, Escape-to-close + focus-on-open), native confirm delete, empty/loading/error states. Status mapping single-sourced (API `InProgress` vs UI `In Progress`, verified not to leak the label into request bodies). 82 vitest tests, ng build clean at 4kB budget. Both gates PASS incl. live docker-compose CRUD smoke with zero orphans. PO trimmed gold-plated search/sort (YAGNI) before acceptance.
- Phase 6.1: `feat: angular auth flow and route guards` — Angular 21.2 workspace under frontend/ (standalone, signals, OnPush, zoneless, vitest); AuthApi/AuthStore (localStorage token, no client JWT decode), functional auth/guest guards, Bearer+401 interceptor with end-anchored login/register exemption, single auth page (login/register tabs, confirm-password, contract error mapping). 37 vitest tests green, ng build clean. Both gates PASS incl. live proxy→API→DB smoke (login user1, generic 401, /me shape). Routes are /login /register /tasks (PO-acked). Carried nits (deferred): auth-page array-order test assertion; routeConfig.path mode coupling.
- Phase 5: `feat: tasks and auth API endpoints` — Auth/Tasks controllers, ApplicationExceptionHandler (400/401/404/409 + opaque 500), JwtBearer 10.0.9 with IdentityModel graph aligned at 8.19.1, named CORS policy from config, lazy-bound fail-fast JwtOptions; 27 new Web tests (135/135 suite-wide). Both gates PASS; verification ran the full live e2e against the seeded DB (login user1, CRUD, cross-user 404, 409, generic 401); all six flagged contract decisions APPROVED and PO-acked.
- Phase 4.2: `feat: jwt token service and bcrypt password hashing` — BcryptPasswordHasher (work factor 12, seed-hash compatibility pinned, malformed-hash → false, null args throw), JwtTokenService (JsonWebTokenHandler, HS256, sub/unique_name claims, fail-fast JwtOptions validation); BCrypt.Net-Next 4.2.0 (verification caught 4.2.1 owner-unlisted on nuget.org — re-pinned), Microsoft.IdentityModel.JsonWebTokens 8.19.1; 21 new tests (108/108 suite-wide). Both gates PASS after fixes.
- Phase 4.1: `feat: npgsql repositories with integration tests` (62526b6) — TaskRepository/UserRepository (Npgsql 10.0.3, NpgsqlDataSource, named-parameter SQL, UPDATE/DELETE user-scoped, 23505 → ConflictException), 17 Testcontainers integration tests incl. forged-userId defense-in-depth proof (87/87 suite-wide). Both gates PASS; reviewer ruled SQLSTATE-only filtering correct over ConstraintName pinning.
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

## Quality review — Phase 4.2 BCrypt + JWT (code-quality-reviewer, 2026-06-12)

Verdict: PASS (no blockers). 19/19 new tests green (run by reviewer). Findings returned to backend-engineer:

- should-fix: `src/TaskFlow.Infrastructure/BcryptPasswordHasher.cs:26` — the `ArgumentException` family catch also swallows `ArgumentNullException` (probed: `Verify(null, hash)` throws `ArgumentNullException('inputKey')`), silently converting a programming error into a false return. Add `ArgumentNullException.ThrowIfNull(password)` (and `passwordHash`) before the try so null arguments fail loudly; the family catch must otherwise stay as-is — probing showed the malformed-hash family genuinely spans three types: empty hash → plain `ArgumentException('salt')`, truncated → `ArgumentOutOfRangeException`, garbage/bad revision → `SaltParseException`. Fails closed today and Application validates first, hence not a blocker.
- Reviewer ruling (requested): the `ExpiryMinutes <= 0` constructor guard is justified, not scope creep — an absent/typoed `Jwt` config section binds ExpiryMinutes to 0 and every token is born expired; same fail-fast misconfiguration class as the missing-key guard. Keep it.
- nit: record the token claim shape in `contracts.md` under `ITokenService` (`sub` = user id GUID, `unique_name` = username, plus iss/aud/exp/iat/nbf) — Phase 5 Web depends on it (`sub` → userId resolution, `unique_name` → `User.Identity.Name`).
- nit: `tests/TaskFlow.Infrastructure.Tests/JwtTokenServiceTests.cs:63` — pinning `SecurityTokenSignatureKeyNotFoundException` couples to Microsoft.IdentityModel 8.x internals (it reports wrong-key as key-not-found); `IsValid == false` is the behaviour. Acceptable as documentation of actual behaviour; expect it to move on a major lib upgrade.
- Note for Phase 5: when `Microsoft.AspNetCore.Authentication.JwtBearer` is added, keep its Microsoft.IdentityModel.* transitive versions aligned with the pinned 8.19.1.

Assessed sound: JwtOptions is right-sized (4 properties, all consumed, no speculative members); static `JsonWebTokenHandler` is thread-safe for CreateToken; seconds-truncated real-now anchor is correct (claims are whole seconds, so exp/iat assert exactly; lifetime validation against the wall clock holds for any realistic run); seed-hash pinning test matches `db/init/02-seed.sql` byte-for-byte; work-factor regex strict on cost, tolerant of `$2a/$2b` revision; no secrets (test key obviously fake), no key material in error messages.
