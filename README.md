[![CI](https://github.com/JRomanAlvia/taskflow/actions/workflows/ci.yml/badge.svg)](https://github.com/JRomanAlvia/taskflow/actions/workflows/ci.yml)

# TaskFlow

TaskFlow is a small task-management application: authenticated users perform full CRUD on
their **own** tasks (title, description, status, due date) and never see anyone else's. It
was built for a technical assessment, so the emphasis is on **architecture, test-driven
development, and a disciplined, reviewable process** rather than feature breadth. The backend
is a .NET 10 Web API under Clean Architecture; the frontend is an Angular 21 single-page app.

---

## Quick start (one command)

**Prerequisite:** [Docker Desktop](https://www.docker.com/products/docker-desktop/) — nothing
else. No .NET SDK, Node, or PostgreSQL needed on the host.

```bash
docker compose up --build
```

Then:

1. Open **http://localhost:4200**
2. Sign in with **`user1`** / **`Demo123!`**

That brings up PostgreSQL (seeded), the API, and the frontend together. First run builds the
images and may take a few minutes; subsequent runs are fast. Add `-d` to run detached.

To stop: `docker compose down` (keeps data) or `docker compose down -v` (resets and re-seeds).

### Demo credentials

The database is seeded automatically on first start with **9 users**, `user1` … `user9`, all
sharing the password **`Demo123!`** (stored only as a BCrypt hash). **`user1`** is the richest
account — about **12 tasks** spanning every status and a mix of past / today / future due
dates — and is the account to use for a walkthrough.

---

## Architecture

Clean Architecture in four .NET projects. **Dependencies point inward only** — the Domain at
the centre knows nothing about the database, the web framework, or any third-party library; the
Application layer defines the port interfaces that Infrastructure implements at runtime.

```
   ┌──────────────────────────────────────────────┐
   │  Web (TaskFlow.Web)                          │  Controllers, DI composition,
   │                                              │  JWT middleware, CORS, errors
   ├──────────────────────────────────────────────┤
   │  Infrastructure (TaskFlow.Infrastructure)    │  Npgsql repositories, JWT
   │                                              │  token service, BCrypt hasher
   ├──────────────────────────────────────────────┤
   │  Application (TaskFlow.Application)          │  Use-case services, validation,
   │                                              │  DTOs, port interfaces
   ├──────────────────────────────────────────────┤
   │  Domain (TaskFlow.Domain)                    │  Entities, enums, invariants
   └──────────────────────────────────────────────┘
        dependency direction: Web → Infrastructure → Application → Domain
        (Application defines the interfaces; Infrastructure implements them)
```

- **.NET 10** ASP.NET Core Web API, **PostgreSQL via the raw Npgsql driver** with hand-written,
  parameterised SQL — **no Entity Framework, Dapper, or Mediator**.
- **Angular 21** SPA (standalone components, signals), served by nginx which also reverse-proxies
  `/api` to the API (same-origin, so no browser CORS on the demo path).
- **JWT** bearer auth + **BCrypt** password hashing (no ASP.NET Core Identity EF stores).

Runtime topology under `docker compose`:

```
   browser ──http──▶ frontend (nginx :4200) ──/api──▶ api (:8080) ──▶ postgres (:5432)
```

For the full rationale and the Architecture Decision Records, see
[`docs/architecture-and-decisions.md`](docs/architecture-and-decisions.md).

---

## API summary

All task endpoints are protected and scoped to the current user; cross-user access returns
**404** (never 403), so a resource's existence is not disclosed.

| Verb | Route | Auth | Purpose |
|---|---|---|---|
| POST | `/api/auth/register` | Public | Create an account (`{ username, password }`; password ≥ 8 chars) → 201, or 400/409 |
| POST | `/api/auth/login` | Public | Authenticate → 200 `{ token }`, or generic 401 |
| GET | `/api/auth/me` | Protected | Current user profile → 200, or 401 |
| GET | `/api/tasks` | Protected | List the user's tasks → 200 |
| GET | `/api/tasks/{id}` | Protected | Get one task → 200, or 404 |
| POST | `/api/tasks` | Protected | Create a task → 201, or 400 |
| PUT | `/api/tasks/{id}` | Protected | Replace a task → 200, or 400/404 |
| DELETE | `/api/tasks/{id}` | Protected | Delete a task → 204, or 404 |

The contract — DTO shapes, error bodies (RFC 7807 ProblemDetails), and the port interfaces — is
the single source of truth in [`.agents/context/contracts.md`](.agents/context/contracts.md).

---

## API explorer (OpenAPI + Scalar)

The API ships an interactive explorer so it can be **demonstrated standalone, without the Angular
UI**. With the stack running (`docker compose up`):

- **Scalar UI:** **http://localhost:5287/scalar**
- **OpenAPI spec:** **http://localhost:5287/openapi/v1.json**

Try the protected endpoints end-to-end, right from the browser:

1. Open **http://localhost:5287/scalar**.
2. Expand **`POST /api/auth/login`**, send `{ "username": "user1", "password": "Demo123!" }`, and
   copy the **`token`** from the 200 response.
3. Click **Authorize** (the lock), paste the raw token into the **Bearer** field, and apply it.
4. Call **`GET /api/tasks`** — you get **user1's 12 tasks**. The other protected endpoints
   (`/api/auth/me`, create / update / delete) work the same way. Calling a protected endpoint
   **without** the token returns **401**. `register` and `login` stay callable without auth.

The spec is generated by the built-in **`Microsoft.AspNetCore.OpenApi`** (ships with the .NET 10
SDK); an OpenAPI document transformer registers the **JWT bearer** security scheme so the protected
endpoints render as secured and Scalar shows the **Authorize** input. **`Scalar.AspNetCore`** renders
the reference UI.

> **Offline-safe for live demos.** Scalar self-hosts its JavaScript bundle from resources embedded
> in the package (served at `/scalar/scalar.js`), and the default web fonts (which would otherwise
> load from a CDN) are disabled — so the explorer renders **without any internet access**. Venue
> wifi being flaky won't blank the page.

> **Intentionally enabled in every environment**, including the Production container, purely so the
> demo is one URL away. This is a deliberate, scoped choice for the assessment — a real production
> deployment would gate the explorer behind an environment check or protect it with auth. The
> caveat is called out in code (`Program.cs`) too, not hidden.

---

## Configuration & secrets

All defaults below are **clearly-labelled local/demo values only — never use them in
production.** The compose stack supplies them so the demo runs with zero setup.

| Setting | Default (demo) | How to override |
|---|---|---|
| JWT signing key | a labelled demo key in `docker-compose.yml` | set **`JWT_SIGNING_KEY`** env var (or a `.env` file next to the compose file) |
| DB connection | `Host=db;…;Username=taskflow;Password=taskflow_dev` | `POSTGRES_USER` / `POSTGRES_PASSWORD` / `POSTGRES_DB` env vars |

Example override with a `.env` file (gitignored):

```bash
# .env  (loaded automatically by docker compose)
JWT_SIGNING_KEY=replace-with-a-real-32+byte-key-from-your-secrets-manager
```

**Running the API outside Docker** (a bare `dotnet run`) needs the JWT key provided to the host,
because `appsettings.Development.json` is **gitignored** and absent from a fresh clone:

```bash
# either an environment variable …
export Jwt__SigningKey="a-local-dev-key-at-least-32-bytes-long-xx"
# … or user-secrets
dotnet user-secrets set "Jwt:SigningKey" "a-local-dev-key-at-least-32-bytes-long-xx" \
  --project src/TaskFlow.Web
```

The host **refuses to start** without a key — fail-fast by design.

**HTTPS behaviour:** HSTS and HTTPS redirection are enforced by default on every non-Development
host. The compose `api` service runs plain HTTP on `:8080` and explicitly opts out via
`TlsTerminatedUpstream=true`, because TLS is meant to terminate at an upstream proxy. This is
fail-safe: any non-Development host that does **not** set that flag enforces HTTPS.

---

## Data & re-seeding

- The seed runs **once**, when the Postgres volume is empty.
- `docker compose down` stops the stack but **keeps the volume** — your data (and any tasks you
  created) survive a restart.
- `docker compose down -v` **deletes the volume**, so the next `up` starts clean and **re-seeds**
  the original 9 users / 50 tasks.

---

## Running the tests

**Backend** (xUnit / NSubstitute / FluentAssertions; **136 tests**). The repository integration
tests use Testcontainers, so **Docker must be running**:

```bash
dotnet test TaskFlow.sln
```

**Frontend** (Vitest; **82 tests**):

```bash
cd frontend
npm ci
npm test
```

> **Note on `npm audit`:** it reports a few high-severity advisories that are confined to
> dev-only Angular build tooling (esbuild/vite transitive dependencies) with no fix currently
> available. They affect the local build/test toolchain only — not the shipped runtime, which
> serves pre-built static assets.

---

## Local development without Docker

You can run each side directly if you have the .NET 10 SDK and Node installed, plus a PostgreSQL
instance the API can reach.

```bash
# API — needs PostgreSQL and the Jwt signing key (see Configuration above)
dotnet run --project src/TaskFlow.Web

# Frontend — ng serve, proxies /api → http://localhost:5287
cd frontend
npm start
```

The dev proxy is configured in [`frontend/proxy.conf.json`](frontend/proxy.conf.json); point it at
wherever the API is listening if you change the port.

---

## Project layout

```
TaskFlow.sln
├─ src/
│  ├─ TaskFlow.Domain/          Entities, enums, invariants
│  ├─ TaskFlow.Application/     Use-case services, validation, port interfaces
│  ├─ TaskFlow.Infrastructure/  Npgsql repositories, JWT service, BCrypt hasher
│  └─ TaskFlow.Web/             ASP.NET Core host: controllers, DI, middleware
├─ tests/                       One test project per layer (incl. Testcontainers)
├─ frontend/                    Angular 21 SPA (standalone components, signals)
├─ db/init/                     Schema + seed SQL (runs on a fresh volume)
├─ docs/                        Architecture/ADRs, project plan, AI-orchestration writeup
├─ .agents/context/            Shared memory: decisions, contracts, conventions, design, state
├─ Dockerfile.api              API image (multi-stage)
└─ docker-compose.yml          db + api + frontend
```

---

## Documentation

- [`docs/architecture-and-decisions.md`](docs/architecture-and-decisions.md) — technical design and ADRs
- [`docs/project-plan.md`](docs/project-plan.md) — phased, test-first plan and commit checkpoints
- [`docs/ai-orchestration-and-genai.md`](docs/ai-orchestration-and-genai.md) — the multi-agent build process
- [`.agents/context/contracts.md`](.agents/context/contracts.md) — the authoritative API contract
</content>
</invoke>
