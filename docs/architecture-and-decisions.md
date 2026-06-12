# Technical Design & Architecture Decision Record

**Project:** TaskFlow — Task Management Application
**Stack:** .NET 10 (LTS) · ASP.NET Core Web API · PostgreSQL (raw Npgsql) · Angular 21 · Docker
**Document purpose:** Record the architecture and the rationale behind each significant technical decision.

---

## 1. Context

The application is a task management system. Authenticated users create, read, update, and delete their own tasks. Each task carries a title, description, status, and due date and belongs to a user. A separate authentication surface handles user registration and login and distinguishes public endpoints from protected ones.

The solution is built under three explicit constraints from the exercise:

- It must follow Clean Architecture, with clear separation of concerns and a business logic layer that does not depend on the data layer or the API.
- It must be developed test-first (TDD), with unit test coverage across all layers.
- It may **not** use Entity Framework, Dapper, or a Mediator library.

## 2. User Story

> **As** a registered user,
> **I want** to manage a personal list of tasks with a title, description, status, and due date,
> **so that** I can keep track of my work and its progress.
>
> Registration and login are required. A user can only see and modify their own tasks. Unauthenticated requests to task endpoints are rejected.

Acceptance criteria:

- A visitor can register with a unique username/email and a password, then log in to receive an access token.
- An authenticated user can create a task, list their tasks, view a single task, update it, and delete it.
- Task status is constrained to a known set of values; the due date and title are validated.
- Protected endpoints reject requests without a valid token; at least one public endpoint is reachable without authentication.

## 3. Architecture Overview

The solution applies Clean Architecture. Dependencies point inward only: outer layers depend on inner layers, never the reverse. The domain sits at the centre and knows nothing about the database, the web framework, or any third-party library.

```
            +--------------------------------------------------+
            |                    Web (API)                     |
            |  Controllers, DI composition root, middleware    |
            +------------------------+-------------------------+
                                     |
            +------------------------v-------------------------+
            |                  Infrastructure                  |
            |  Npgsql repositories, JWT service, hashing       |
            +------------------------+-------------------------+
                                     |
            +------------------------v-------------------------+
            |                   Application                    |
            |  Use cases / services, validation, port          |
            |  interfaces (ITaskRepository, ITokenService...)  |
            +------------------------+-------------------------+
                                     |
            +------------------------v-------------------------+
            |                     Domain                       |
            |  Entities, value objects, domain rules           |
            +--------------------------------------------------+

   Dependency direction: Web -> Infrastructure -> Application -> Domain
   The Application layer defines interfaces; Infrastructure implements them.
```

The business logic layer (Application) depends only on Domain and on interfaces it defines itself. Concrete data access lives in Infrastructure and is injected at runtime, so the business rules remain independent of both the database and the API, as required.

## 4. Project Structure

```
TaskFlow.sln
 ├─ src/
 │   ├─ TaskFlow.Domain/            # Entities, value objects, enums, domain exceptions
 │   ├─ TaskFlow.Application/       # Services/use cases, DTOs, validators, port interfaces
 │   ├─ TaskFlow.Infrastructure/    # Npgsql repositories, JWT token service, BCrypt hasher
 │   └─ TaskFlow.Api/               # ASP.NET Core host, controllers, DI, middleware
 ├─ tests/
 │   ├─ TaskFlow.Domain.Tests/
 │   ├─ TaskFlow.Application.Tests/
 │   ├─ TaskFlow.Infrastructure.Tests/   # Integration tests against PostgreSQL (Testcontainers)
 │   └─ TaskFlow.Api.Tests/
 ├─ frontend/                       # Angular 21 application
 ├─ db/                             # Schema + seed SQL scripts
 ├─ docker-compose.yml
 ├─ global.json                     # Pins the .NET 10 SDK for reproducible builds
 └─ README.md
```

## 5. Technology Stack

| Concern | Choice | Notes |
|---|---|---|
| Runtime | .NET 10 (LTS) | Supported through November 2028; pinned via `global.json`. |
| API | ASP.NET Core Web API | Single host; Auth and Tasks controller groups. |
| Data store | PostgreSQL | Accessed with the raw Npgsql ADO.NET driver. |
| Data access | Hand-written SQL via Npgsql | No ORM, per the exercise constraints. |
| Authentication | JWT bearer tokens | `Microsoft.AspNetCore.Authentication.JwtBearer`. |
| Password hashing | BCrypt (`BCrypt.Net-Next`) | Avoids ASP.NET Core Identity's EF-based stores. |
| Validation | FluentValidation | Centralised request/command validation in Application. |
| Testing | xUnit, NSubstitute, FluentAssertions | Unit tests across all layers. |
| Integration testing | Testcontainers for .NET | Repository tests run against a real PostgreSQL container. |
| Frontend | Angular 21 (standalone components, signals) | Responsive, typed HTTP client, route guards. |
| Packaging | Docker + docker-compose | API, database, and frontend brought up together. |

## 6. Data Model

Two tables, each with a primary key and at least two additional fields, satisfying the data requirement.

**users**

| Column | Type | Notes |
|---|---|---|
| id | uuid | Primary key |
| username | text | Unique, not null |
| password_hash | text | BCrypt hash, not null |
| created_at | timestamptz | Default now() |

**tasks**

| Column | Type | Notes |
|---|---|---|
| id | uuid | Primary key |
| user_id | uuid | Foreign key to users.id |
| title | text | Not null |
| description | text | Nullable |
| status | text | Constrained to: `Pending`, `InProgress`, `Done` |
| due_date | timestamptz | Nullable |
| created_at | timestamptz | Default now() |
| updated_at | timestamptz | Updated on modification |

## 7. API Surface

**Authentication (public unless noted)**

| Verb | Route | Auth | Purpose |
|---|---|---|---|
| POST | `/api/auth/register` | Public | Create a user account. |
| POST | `/api/auth/login` | Public | Authenticate and return a JWT. |
| GET | `/api/auth/me` | Protected | Return the current user's profile (demonstrates an authorized endpoint). |

**Tasks (all protected, scoped to the current user)**

| Verb | Route | Purpose |
|---|---|---|
| GET | `/api/tasks` | List the user's tasks. |
| GET | `/api/tasks/{id}` | Retrieve a single task. |
| POST | `/api/tasks` | Create a task. |
| PUT | `/api/tasks/{id}` | Update a task. |
| DELETE | `/api/tasks/{id}` | Delete a task. |

Each endpoint returns appropriate status codes (200/201/204 for success; 400, 401, 403, 404 for the corresponding failure modes).

## 8. Security & Validation

- Passwords are never stored in plain text; only BCrypt hashes are persisted.
- JWTs are signed with a symmetric key supplied via configuration/environment variables, never committed to source control.
- Task endpoints enforce ownership: a user cannot read or modify another user's tasks; cross-user access returns 404 rather than 403 to avoid leaking resource existence.
- All SQL is parameterised through Npgsql parameters, preventing SQL injection.
- Inbound requests are validated in the Application layer before reaching the data layer; invalid input returns 400 with a structured error.
- Cross-origin access is restricted by a named CORS policy that allows only the Angular application's origin, rather than a permissive wildcard.
- Authentication failures return a generic message regardless of whether the username exists, to avoid account enumeration.
- HTTPS is enforced at the API host (with HSTS), so tokens and credentials are not transmitted in clear text.

A deliberate baseline is implemented for this scope rather than gold-plating. Measures consciously deferred — and called out as future work in the presentation — include API rate limiting on the auth endpoints, account lockout and MFA, refresh-token rotation, and security-headers middleware.

---

## 9. Architecture Decision Records

### ADR-001 — Clean Architecture with four projects
**Decision:** Separate Domain, Application, Infrastructure, and Web into distinct projects, with dependencies pointing inward.
**Rationale:** Enforces separation of concerns at the compiler level — the Domain and Application projects cannot reference Infrastructure or the web framework even by accident. This directly satisfies the requirement that the business logic layer be independent of the data layer and the API.
**Trade-off:** More projects and initial setup than a single-project API, justified by testability and the explicit evaluation criteria.

### ADR-002 — Raw Npgsql instead of an ORM
**Decision:** Implement the data access layer with hand-written, parameterised SQL through the Npgsql ADO.NET driver.
**Rationale:** Entity Framework and Dapper are prohibited. Raw Npgsql demonstrates direct command of SQL and the data layer, gives full control over queries, and keeps the dependency surface small. PostgreSQL is also a listed bonus skill for the role.
**Trade-off:** More boilerplate for mapping rows to objects. Mitigated by small, focused repository methods and a single shared mapping helper to keep the code DRY.

### ADR-003 — Plain application services instead of a Mediator
**Decision:** Orchestrate use cases with plain, injectable application services rather than a Mediator library.
**Rationale:** Mediator libraries are prohibited, and for an application of this size they add indirection without proportional benefit (KISS). Explicit services keep the call path readable and easy to test.
**Trade-off:** No automatic pipeline behaviours; cross-cutting concerns (validation, logging) are wired explicitly, which is acceptable at this scope.

### ADR-004 — JWT + BCrypt for authentication
**Decision:** Use JWT bearer tokens for authorization and BCrypt for password hashing, rather than ASP.NET Core Identity.
**Rationale:** Identity's default persistence is built on Entity Framework, which is prohibited. JWT plus a custom users table keeps authentication framework-agnostic and fully under our control, and BCrypt is a well-established adaptive hashing algorithm.
**Trade-off:** We implement registration, login, and token issuance ourselves rather than relying on Identity's scaffolding. This is a deliberate demonstration of the underlying mechanics.

### ADR-005 — Single API host with two controller groups
**Decision:** Expose authentication and task endpoints from a single ASP.NET Core host, organised as separate Auth and Tasks controllers, rather than two physical services.
**Rationale:** The exercise's "second API" requirement is satisfied logically through clearly separated controllers and route prefixes, while a single host keeps deployment and the Docker setup simple (KISS).
**Trade-off:** The two surfaces share a process. For this scope that is appropriate; the controller separation leaves a clean seam if they ever need to be split.

### ADR-006 — .NET 10 (LTS)
**Decision:** Target .NET 10.
**Rationale:** .NET 10 is the current Long Term Support release (GA November 2025, supported to November 2028) and is stable and production-ready. The SDK version is pinned in `global.json` for reproducible builds.
**Fallback:** .NET 8 (also LTS) is a drop-in fallback should the build environment require it; no .NET 10-exclusive features are relied upon in a way that would block a downgrade.

### ADR-007 — Angular 21 for the frontend
**Decision:** Build the frontend with Angular 21.
**Rationale:** The target role centres on Angular (version 16 or newer); Angular 21 demonstrates that exact competency. Standalone components and signals provide a clean, modern state model.
**Trade-off:** Angular has a steeper setup than a minimal React app, which is acceptable given direct alignment with the role.

### ADR-008 — Test-driven development with xUnit and Testcontainers
**Decision:** Write tests first across all layers using xUnit, NSubstitute (mocking), and FluentAssertions; test the data layer against a real PostgreSQL instance via Testcontainers.
**Rationale:** TDD is an explicit evaluation criterion. Testing repositories against a real database (rather than mocks) verifies the hand-written SQL actually behaves as intended.
**Trade-off:** Integration tests require a container runtime; this is already available because the project is containerised.

### ADR-009 — Containerisation with docker-compose
**Decision:** Provide a `docker-compose.yml` that starts the API, PostgreSQL, and the Angular frontend together, with seed data loaded on startup.
**Rationale:** Not required by the exercise, but it makes the project trivial to run during the live demo and is a listed bonus skill for the role. One command brings the full stack up in a known-good state.
**Trade-off:** Additional configuration to maintain, offset by demo reliability and reproducibility.
