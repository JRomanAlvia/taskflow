# Project Plan & Task Breakdown

**Project:** TaskFlow — Task Management Application
**Approach:** Clean Architecture, test-first (TDD), built inside-out (Domain first, UI last), with commits per functional unit.

---

## 1. Principles for the Plan

Work proceeds from the centre of the architecture outward: Domain, then Application, then Infrastructure, then API, then frontend. Each layer is driven by tests written before the implementation. Backend and frontend can overlap once the API contract is fixed, because both sides work against the contract recorded in shared memory. Nothing is committed until it forms a working, reviewed unit.

## 2. Phases

### Phase 0 — Foundations
- Create the solution and the four source projects plus their test projects.
- Add `global.json` pinning the .NET 10 SDK.
- Establish shared memory (`.agents/context/`) and seed it with the confirmed decisions, conventions, and the draft API contract.
- Stand up `docker-compose` with PostgreSQL and a database init/seed script.

**Definition of done:** solution builds; an empty test run is green; PostgreSQL starts and seeds via compose.

### Phase 1 — UI design (Claude Design)
- Run the Claude Design prompt to produce the prototype and a small design system.
- Review and refine the design; record the component breakdown, layout, and design tokens in `design.md`.

**Definition of done:** an approved prototype and design system captured in shared memory, ready for the Frontend Engineer to implement against.

### Phase 2 — Domain
- Write tests for the `TaskItem` and `User` entities and their invariants (required fields, valid status), then implement them.

**Definition of done:** domain entities enforce their invariants; all domain tests pass.

### Phase 3 — Application (business logic)
- Define the port interfaces (`ITaskRepository`, `IUserRepository`, `IPasswordHasher`, `ITokenService`).
- Write tests for each use case (create, read, list, update, delete task; register, login) with dependencies substituted, then implement the handlers and validation.

**Definition of done:** all use cases covered by passing tests; the Application project references only Domain and its own interfaces — no Infrastructure or web dependency.

### Phase 4 — Infrastructure (data access & security)
- Implement the Npgsql repositories with parameterised SQL, the BCrypt password hasher, and the JWT token service.
- Write integration tests that run the repositories against a real PostgreSQL instance via Testcontainers.

**Definition of done:** repository integration tests pass against a real database; no Entity Framework, Dapper, or Mediator anywhere in the project.

### Phase 5 — API
- Write API-level tests for the Auth and Tasks controllers (success and failure paths, status codes, authorization), then implement the controllers, DI composition, JWT middleware, and error handling.

**Definition of done:** all endpoints behave per the contract with correct status codes; protected endpoints reject unauthenticated requests; API tests pass.

### Phase 6 — Frontend (Angular)
- Implement the Angular application against the design reference and the API contract: authentication (login/register, token handling, route guards), the tasks dashboard, and the create/edit form with inline validation.
- Organise components and state cleanly; keep the HTTP layer typed and isolated in services.

**Definition of done:** full CRUD works end-to-end against the API; the UI is responsive and matches the design; no errors in the browser console.

### Phase 7 — Hardening, documentation, and demo readiness
- Confirm seeded demo credentials and sample tasks load on a fresh start.
- Write the README (setup, run via docker-compose, demo credentials, architecture summary).
- Full pass for warnings, edge cases, and a clean end-to-end run.

**Definition of done:** one `docker compose up` brings up the full stack with seeded data; README is complete; the end-to-end demo runs without errors or console warnings.

## 3. Commit Checkpoints

Each checkpoint is a functional, reviewed unit committed with a Conventional Commit message after both review gates pass. Indicative sequence:

| # | Commit (indicative) | Phase |
|---|---|---|
| 1 | `chore: scaffold solution, projects, and docker-compose` | 0 |
| 2 | `feat: task and user domain entities with invariants` | 2 |
| 3 | `feat: task CRUD use cases with validation` | 3 |
| 4 | `feat: auth use cases (register, login)` | 3 |
| 5 | `feat: npgsql repositories with integration tests` | 4 |
| 6 | `feat: jwt token service and bcrypt password hashing` | 4 |
| 7 | `feat: tasks and auth API endpoints` | 5 |
| 8 | `feat: angular auth flow and route guards` | 6 |
| 9 | `feat: angular tasks dashboard and task form` | 6 |
| 10 | `docs: readme, seed data, and demo credentials` | 7 |

Empty or non-functional scaffolding is never committed on its own; it is committed as part of the first functional unit that uses it.

## 4. Parallelisation

After Phase 1 (design) and the API contract are fixed, the Frontend Engineer can begin building screens against the contract while the Backend Engineer completes Phases 4–5. The contract in shared memory is the agreement that keeps the two tracks consistent; any change to it is reviewed before both sides adopt it.

## 5. Definition of Done (project level)

- Clean Architecture boundaries hold and are demonstrable (the Application project has no reference to Infrastructure or the web framework).
- Test coverage spans all layers; the build and the full test suite are green.
- No Entity Framework, Dapper, or Mediator is present.
- The full stack runs from a single `docker compose up` with seeded data and demo credentials.
- The frontend performs full CRUD, is responsive, and produces no console warnings.
- The README and the design, decisions, and orchestration documents are complete and consistent.
